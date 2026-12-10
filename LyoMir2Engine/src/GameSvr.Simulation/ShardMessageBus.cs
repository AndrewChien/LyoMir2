namespace GameSvr.Simulation;

public enum ShardMessageKind : byte
{
    Command = 1,
    Event = 2
}

public readonly record struct ShardMessageHeader(
    ShardMessageKind Kind,
    string SourceShard,
    string TargetShard,
    long SourceTick,
    EntityId TargetEntity,
    long Sequence)
{
    public bool IsValid =>
        Kind is ShardMessageKind.Command or ShardMessageKind.Event
        && !string.IsNullOrWhiteSpace(SourceShard)
        && !string.IsNullOrWhiteSpace(TargetShard)
        && SourceTick >= 0
        && TargetEntity.IsValid
        && Sequence > 0;
}

public readonly record struct ShardMessage<TPayload>(
    ShardMessageHeader Header,
    TPayload Payload)
    where TPayload : struct;

public delegate void ShardMessageHandler<TPayload>(in ShardMessage<TPayload> message)
    where TPayload : struct;

public readonly record struct ShardMessageDrainResult(
    int Delivered,
    int Stale,
    int Deferred,
    int Remaining,
    long FirstSequence,
    long LastSequence)
{
    public int Processed => Delivered + Stale;
}

public readonly record struct ShardMessageBusMetrics(
    int RegisteredTargets,
    int RegisteredRoutes,
    int Pending,
    int Capacity,
    long Published,
    long Rejected,
    long Delivered,
    long Stale,
    long Deferred);

/// <summary>
/// Bounded MPSC/single-consumer inboxes for cross-shard commands and events.
/// Routes are registered before use so the publish hot path never grows dictionaries or queues.
/// Sequence numbers are monotonic per source-target route and assigned only to accepted messages.
/// </summary>
public sealed class ShardMessageBus<TPayload>
    where TPayload : struct
{
    private sealed class Inbox
    {
        public Inbox(int capacity, int maximumSources)
        {
            Messages = new ShardMessage<TPayload>[capacity];
            NextSequenceBySource = new Dictionary<string, long>(maximumSources, StringComparer.Ordinal);
        }

        public readonly object Sync = new();
        public readonly ShardMessage<TPayload>[] Messages;
        public readonly Dictionary<string, long> NextSequenceBySource;
        public int Head;
        public int Tail;
        public int Count;
        public int Draining;
        public long Published;
        public long Rejected;
        public long Delivered;
        public long Stale;
        public long Deferred;
    }

    private readonly object _registrationSync = new();
    private readonly Dictionary<string, Inbox> _inboxes;
    private readonly int _maximumTargets;
    private readonly int _maximumSourcesPerTarget;
    private readonly int _capacityPerTarget;

    public ShardMessageBus(int maximumTargets, int maximumSourcesPerTarget, int capacityPerTarget)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumTargets);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumSourcesPerTarget);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacityPerTarget);
        _maximumTargets = maximumTargets;
        _maximumSourcesPerTarget = maximumSourcesPerTarget;
        _capacityPerTarget = capacityPerTarget;
        _inboxes = new Dictionary<string, Inbox>(maximumTargets, StringComparer.Ordinal);
    }

    public int MaximumTargets => _maximumTargets;

    public int MaximumSourcesPerTarget => _maximumSourcesPerTarget;

    public int CapacityPerTarget => _capacityPerTarget;

    public bool TryRegisterTarget(string targetShard)
    {
        ValidateShardId(targetShard, nameof(targetShard));
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                   _registrationSync,
                   96,
                   "GameSvr.Simulation/ShardMessageBus.cs :: _registrationSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_inboxes.ContainsKey(targetShard))
                {
                    return true;
                }
                if (_inboxes.Count >= _maximumTargets)
                {
                    return false;
                }
                _inboxes.Add(targetShard, new Inbox(_capacityPerTarget, _maximumSourcesPerTarget));
                return true;
            }
        }
    }

    public bool TryRegisterRoute(string sourceShard, string targetShard)
    {
        ValidateShardId(sourceShard, nameof(sourceShard));
        ValidateShardId(targetShard, nameof(targetShard));
        if (!TryGetInbox(targetShard, out Inbox inbox))
        {
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                   inbox.Sync,
                   97,
                   "GameSvr.Simulation/ShardMessageBus.cs :: inbox.Sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (inbox.NextSequenceBySource.ContainsKey(sourceShard))
                {
                    return true;
                }
                if (inbox.NextSequenceBySource.Count >= _maximumSourcesPerTarget)
                {
                    return false;
                }
                inbox.NextSequenceBySource.Add(sourceShard, 0);
                return true;
            }
        }
    }

    public bool TryPublish(
        ShardMessageKind kind,
        string sourceShard,
        string targetShard,
        long sourceTick,
        EntityId targetEntity,
        in TPayload payload,
        out long sequence)
    {
        ValidateKind(kind);
        ValidateShardId(sourceShard, nameof(sourceShard));
        ValidateShardId(targetShard, nameof(targetShard));
        ArgumentOutOfRangeException.ThrowIfNegative(sourceTick);
        if (!targetEntity.IsValid)
        {
            throw new ArgumentException("目标实体句柄必须包含有效 index 与 generation。", nameof(targetEntity));
        }
        if (!TryGetInbox(targetShard, out Inbox inbox))
        {
            sequence = 0;
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                   inbox.Sync,
                   97,
                   "GameSvr.Simulation/ShardMessageBus.cs :: inbox.Sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!inbox.NextSequenceBySource.TryGetValue(sourceShard, out long previous)
                    || inbox.Count >= inbox.Messages.Length
                    || previous == long.MaxValue)
                {
                    inbox.Rejected++;
                    sequence = 0;
                    return false;
                }

                sequence = previous + 1;
                inbox.NextSequenceBySource[sourceShard] = sequence;
                inbox.Messages[inbox.Tail] = new ShardMessage<TPayload>(
                    new ShardMessageHeader(
                        kind,
                        sourceShard,
                        targetShard,
                        sourceTick,
                        targetEntity,
                        sequence),
                    payload);
                inbox.Tail = (inbox.Tail + 1) % inbox.Messages.Length;
                inbox.Count++;
                inbox.Published++;
                return true;
            }
        }
    }

    public ShardMessageDrainResult DrainTarget(
        string targetShard,
        long targetTick,
        int maximumMessages,
        Func<EntityId, bool> isCurrentEntity,
        ShardMessageHandler<TPayload> handler)
    {
        ValidateShardId(targetShard, nameof(targetShard));
        ArgumentOutOfRangeException.ThrowIfNegative(targetTick);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumMessages);
        ArgumentNullException.ThrowIfNull(isCurrentEntity);
        ArgumentNullException.ThrowIfNull(handler);
        if (!TryGetInbox(targetShard, out Inbox inbox))
        {
            throw new KeyNotFoundException($"目标分片未注册：{targetShard}。");
        }
        if (Interlocked.CompareExchange(ref inbox.Draining, 1, 0) != 0)
        {
            throw new InvalidOperationException($"目标分片同一时刻只允许一个消息消费者：{targetShard}。");
        }

        int delivered = 0;
        int stale = 0;
        int deferred = 0;
        long firstSequence = 0;
        long lastSequence = 0;
        try
        {
            while (delivered + stale < maximumMessages)
            {
                ShardMessage<TPayload> message;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                           inbox.Sync,
                   97,
                           "GameSvr.Simulation/ShardMessageBus.cs :: inbox.Sync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (inbox.Count == 0)
                        {
                            break;
                        }
                        message = inbox.Messages[inbox.Head];
                        if (message.Header.SourceTick > targetTick)
                        {
                            deferred = 1;
                            inbox.Deferred++;
                            break;
                        }
                        inbox.Messages[inbox.Head] = default;
                        inbox.Head = (inbox.Head + 1) % inbox.Messages.Length;
                        inbox.Count--;
                    }
                }

                if (firstSequence == 0)
                {
                    firstSequence = message.Header.Sequence;
                }
                lastSequence = message.Header.Sequence;
                if (!isCurrentEntity(message.Header.TargetEntity))
                {
                    stale++;
                    Interlocked.Increment(ref inbox.Stale);
                    continue;
                }

                handler(in message);
                delivered++;
                Interlocked.Increment(ref inbox.Delivered);
            }

            int remaining;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                       inbox.Sync,
                   97,
                       "GameSvr.Simulation/ShardMessageBus.cs :: inbox.Sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    remaining = inbox.Count;
                }
            }
            return new ShardMessageDrainResult(
                delivered,
                stale,
                deferred,
                remaining,
                firstSequence,
                lastSequence);
        }
        finally
        {
            Volatile.Write(ref inbox.Draining, 0);
        }
    }

    public ShardMessageBusMetrics Metrics
    {
        get
        {
            Inbox[] inboxes;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                       _registrationSync,
                   96,
                       "GameSvr.Simulation/ShardMessageBus.cs :: _registrationSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    inboxes = _inboxes.Values.ToArray();
                }
            }

            int routes = 0;
            int pending = 0;
            long published = 0;
            long rejected = 0;
            long delivered = 0;
            long stale = 0;
            long deferred = 0;
            for (int index = 0; index < inboxes.Length; index++)
            {
                Inbox inbox = inboxes[index];
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                           inbox.Sync,
                   97,
                           "GameSvr.Simulation/ShardMessageBus.cs :: inbox.Sync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        routes += inbox.NextSequenceBySource.Count;
                        pending += inbox.Count;
                        published += inbox.Published;
                        rejected += inbox.Rejected;
                        delivered += Volatile.Read(ref inbox.Delivered);
                        stale += Volatile.Read(ref inbox.Stale);
                        deferred += Volatile.Read(ref inbox.Deferred);
                    }
                }
            }
            return new ShardMessageBusMetrics(
                inboxes.Length,
                routes,
                pending,
                checked(inboxes.Length * _capacityPerTarget),
                published,
                rejected,
                delivered,
                stale,
                deferred);
        }
    }

    private bool TryGetInbox(string targetShard, out Inbox inbox)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(
                   _registrationSync,
                   96,
                   "GameSvr.Simulation/ShardMessageBus.cs :: _registrationSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_inboxes.TryGetValue(targetShard, out Inbox? found))
                {
                    inbox = found;
                    return true;
                }
                inbox = null!;
                return false;
            }
        }
    }

    private static void ValidateKind(ShardMessageKind kind)
    {
        if (kind is not (ShardMessageKind.Command or ShardMessageKind.Event))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private static void ValidateShardId(string shardId, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(shardId))
        {
            throw new ArgumentException("分片 ID 不能为空。", parameterName);
        }
    }
}