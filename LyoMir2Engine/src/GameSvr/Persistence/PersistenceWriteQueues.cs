namespace GameSvr;

internal enum PersistenceWriteDomain
{
    Account = 1,
    Character = 2,
    Item = 3,
    Guild = 4,
    WorldState = 5,
    Audit = 6,
    Ranking = 7
}

internal sealed class PersistenceWriteQueueOptions
{
    internal const int DefaultAccountCapacity = 1024;
    internal const int DefaultCharacterCapacity = 1000;
    internal const int DefaultItemCapacity = 4096;
    internal const int DefaultGuildCapacity = 512;
    internal const int DefaultWorldStateCapacity = 512;
    internal const int DefaultAuditCapacity = 8192;
    internal const int DefaultRankingCapacity = 512;
    internal const int DefaultLoadRequestCapacity = 1024;

    internal int AccountCapacity { get; init; } = DefaultAccountCapacity;
    internal int CharacterCapacity { get; init; } = DefaultCharacterCapacity;
    internal int ItemCapacity { get; init; } = DefaultItemCapacity;
    internal int GuildCapacity { get; init; } = DefaultGuildCapacity;
    internal int WorldStateCapacity { get; init; } = DefaultWorldStateCapacity;
    internal int AuditCapacity { get; init; } = DefaultAuditCapacity;
    internal int RankingCapacity { get; init; } = DefaultRankingCapacity;
    internal int LoadRequestCapacity { get; init; } = DefaultLoadRequestCapacity;

    internal int GetCapacity(PersistenceWriteDomain domain)
    {
        int capacity = domain switch
        {
            PersistenceWriteDomain.Account => AccountCapacity,
            PersistenceWriteDomain.Character => CharacterCapacity,
            PersistenceWriteDomain.Item => ItemCapacity,
            PersistenceWriteDomain.Guild => GuildCapacity,
            PersistenceWriteDomain.WorldState => WorldStateCapacity,
            PersistenceWriteDomain.Audit => AuditCapacity,
            PersistenceWriteDomain.Ranking => RankingCapacity,
            _ => throw new ArgumentOutOfRangeException(nameof(domain), domain, "未知持久化写入域。")
        };

        return capacity > 0
            ? capacity
            : throw new ArgumentOutOfRangeException(nameof(domain), capacity, "持久化写队列容量必须大于 0。");
    }
}

internal sealed class PersistenceWriteEnvelope
{
    internal long Sequence { get; init; }
    internal int Revision { get; init; }
    internal PersistenceWriteDomain Domain { get; init; }
    internal string EntityKey { get; init; } = string.Empty;
    internal string Operation { get; init; } = string.Empty;
    internal object Payload { get; init; } = null!;
    internal DateTime EnqueuedAtUtc { get; init; }
}

internal readonly record struct PersistenceWorldHandoffMetrics(
    int Capacity,
    int LoadedCharacterPending,
    int GoldNotificationPending,
    long LoadedCharacterRejected,
    long GoldNotificationRejected);

internal readonly record struct PersistenceLoadQueueMetrics(
    int Capacity,
    int Pending,
    int HighWatermark,
    long Accepted,
    long Completed,
    long RejectedCapacity,
    long RejectedStopped,
    bool Accepting);

internal readonly record struct PersistenceWriteQueueMetrics(
    PersistenceWriteDomain Domain,
    int Capacity,
    int Depth,
    int InFlight,
    int HighWatermark,
    long Accepted,
    long Completed,
    long Coalesced,
    long Retried,
    long RejectedCapacity,
    long RejectedStopped,
    bool Accepting);

internal sealed class DeferredPersistenceWrite
{
    private readonly Func<bool> _execute;

    internal DeferredPersistenceWrite(Func<bool> execute)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
    }

    internal bool Execute()
    {
        return _execute();
    }
}

internal sealed class PersistenceWriteQueueSet
{
    private sealed class DomainQueue
    {
        private readonly object _gate = new();
        private readonly List<PersistenceWriteEnvelope> _items;
        private readonly HashSet<PersistenceWriteEnvelope> _inFlight = new();
        private readonly HashSet<string> _leasedEntityKeys = new(StringComparer.OrdinalIgnoreCase);
        private bool _accepting = true;
        private int _highWatermark;
        private long _accepted;
        private long _completed;
        private long _coalesced;
        private long _retried;
        private long _rejectedCapacity;
        private long _rejectedStopped;

        internal DomainQueue(PersistenceWriteDomain domain, int capacity)
        {
            Domain = domain;
            Capacity = capacity;
            _items = new List<PersistenceWriteEnvelope>(Math.Min(capacity, 256));
        }

        internal PersistenceWriteDomain Domain { get; }
        internal int Capacity { get; }

        internal bool TryEnqueue(
            string entityKey,
            string operation,
            object payload,
            Func<long> nextSequence,
            out PersistenceWriteEnvelope envelope,
            out string rejectionReason)
        {
            var sequence = nextSequence();
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return TryEnqueueUnderLock(entityKey, operation, payload, sequence, out envelope, out rejectionReason);
                }
            }
        }

        private bool TryEnqueueUnderLock(
            string entityKey,
            string operation,
            object payload,
            long sequence,
            out PersistenceWriteEnvelope envelope,
            out string rejectionReason)
        {
            if (!_accepting)
            {
                _rejectedStopped++;
                envelope = null;
                rejectionReason = "队列已停止接收新写入";
                return false;
            }

            if (_items.Count >= Capacity)
            {
                _rejectedCapacity++;
                envelope = null;
                rejectionReason = $"队列已达到硬容量 {Capacity}";
                return false;
            }

            envelope = new PersistenceWriteEnvelope
            {
                Sequence = sequence,
                Revision = 1,
                Domain = Domain,
                EntityKey = entityKey,
                Operation = operation,
                Payload = payload,
                EnqueuedAtUtc = DateTime.UtcNow
            };
            var insertIndex = _items.Count;
            while (insertIndex > 0 && _items[insertIndex - 1].Sequence > sequence)
            {
                insertIndex--;
            }

            _items.Insert(insertIndex, envelope);
            _accepted++;
            if (_items.Count > _highWatermark)
            {
                _highWatermark = _items.Count;
            }

            rejectionReason = string.Empty;
            return true;
        }

        internal bool TryEnqueueOrCoalesce(
            string entityKey,
            string operation,
            object payload,
            Func<long> nextSequence,
            Func<PersistenceWriteEnvelope, bool> canSupersede,
            out PersistenceWriteEnvelope envelope,
            out PersistenceWriteEnvelope supersededEnvelope,
            out string rejectionReason)
        {
            ArgumentNullException.ThrowIfNull(canSupersede);
            var reservedSequence = nextSequence();
            while (true)
            {
                PersistenceWriteEnvelope candidate = null;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (!_accepting)
                        {
                            _rejectedStopped++;
                            envelope = null;
                            supersededEnvelope = null;
                            rejectionReason = "队列已停止接收新写入";
                            return false;
                        }

                        for (var index = _items.Count - 1; index >= 0; index--)
                        {
                            var current = _items[index];
                            if (!string.Equals(current.EntityKey, entityKey, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            if (!_inFlight.Contains(current))
                            {
                                candidate = current;
                            }

                            break;
                        }

                        if (candidate == null)
                        {
                            supersededEnvelope = null;
                            return TryEnqueueUnderLock(entityKey, operation, payload, reservedSequence, out envelope, out rejectionReason);
                        }
                    }
                }

                var shouldSupersede = canSupersede(candidate);
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        var candidateIndex = -1;
                        for (var index = _items.Count - 1; index >= 0; index--)
                        {
                            if (ReferenceEquals(_items[index], candidate))
                            {
                                candidateIndex = index;
                                break;
                            }
                        }

                        if (candidateIndex < 0 || _inFlight.Contains(candidate))
                        {
                            continue;
                        }

                        if (!shouldSupersede)
                        {
                            supersededEnvelope = null;
                            return TryEnqueueUnderLock(entityKey, operation, payload, reservedSequence, out envelope, out rejectionReason);
                        }

                        supersededEnvelope = candidate;
                        envelope = new PersistenceWriteEnvelope
                        {
                            Sequence = candidate.Sequence,
                            Revision = candidate.Revision + 1,
                            Domain = Domain,
                            EntityKey = entityKey,
                            Operation = operation,
                            Payload = payload,
                            EnqueuedAtUtc = candidate.EnqueuedAtUtc
                        };
                        _items[candidateIndex] = envelope;
                        _accepted++;
                        _coalesced++;
                        rejectionReason = string.Empty;
                        return true;
                    }
                }
            }
        }

        internal PersistenceWriteEnvelope[] Snapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.ToArray();
                }
            }
        }

        internal bool TryLeaseNext(ISet<string> excludedEntityKeys, out PersistenceWriteEnvelope envelope)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    foreach (PersistenceWriteEnvelope candidate in _items)
                    {
                        if (_leasedEntityKeys.Contains(candidate.EntityKey)
                            || (excludedEntityKeys != null && excludedEntityKeys.Contains(candidate.EntityKey)))
                        {
                            continue;
                        }

                        envelope = candidate;
                        _leasedEntityKeys.Add(candidate.EntityKey);
                        _inFlight.Add(candidate);
                        return true;
                    }

                    envelope = null;
                    return false;
                }
            }
        }

        internal bool HasEarlierPending(long sequence)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _items.Count > 0 && _items[0].Sequence < sequence;
                }
            }
        }

        internal bool Complete(PersistenceWriteEnvelope envelope)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_inFlight.Remove(envelope))
                    {
                        return false;
                    }

                    int index = _items.IndexOf(envelope);
                    if (index < 0)
                    {
                        _leasedEntityKeys.Remove(envelope.EntityKey);
                        return false;
                    }

                    _items.RemoveAt(index);
                    _leasedEntityKeys.Remove(envelope.EntityKey);
                    _completed++;
                    return true;
                }
            }
        }

        internal bool ReleaseForRetry(PersistenceWriteEnvelope envelope)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_inFlight.Remove(envelope))
                    {
                        return false;
                    }

                    _leasedEntityKeys.Remove(envelope.EntityKey);
                    _retried++;
                    return true;
                }
            }
        }

        internal int Clear(Action<PersistenceWriteEnvelope> onRemoved)
        {
            PersistenceWriteEnvelope[] removed;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_inFlight.Count > 0)
                    {
                        throw new InvalidOperationException($"{Domain} 持久化队列仍有 {_inFlight.Count} 个在途写入，禁止并发清空。");
                    }

                    removed = _items.ToArray();
                    _items.Clear();
                    _leasedEntityKeys.Clear();
                    _completed += removed.Length;
                }
            }

            if (onRemoved != null)
            {
                foreach (PersistenceWriteEnvelope envelope in removed)
                {
                    onRemoved(envelope);
                }
            }

            return removed.Length;
        }

        internal void Visit(Action<PersistenceWriteEnvelope> visitor)
        {
            ArgumentNullException.ThrowIfNull(visitor);
            PersistenceWriteEnvelope[] snapshot;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = _items.ToArray();
                }
            }

            foreach (PersistenceWriteEnvelope envelope in snapshot)
            {
                visitor(envelope);
            }
        }

        internal bool Any(Func<PersistenceWriteEnvelope, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            PersistenceWriteEnvelope[] snapshot;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = _items.ToArray();
                }
            }

            return snapshot.Any(predicate);
        }

        internal void StopAccepting()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _accepting = false;
                }
            }
        }

        internal PersistenceWriteQueueMetrics GetMetrics()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 28, "GameSvr/Persistence/PersistenceWriteQueues.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new PersistenceWriteQueueMetrics(
                        Domain,
                        Capacity,
                        _items.Count,
                        _inFlight.Count,
                        _highWatermark,
                        _accepted,
                        _completed,
                        _coalesced,
                        _retried,
                        _rejectedCapacity,
                        _rejectedStopped,
                        _accepting);
                }
            }
        }
    }

    private readonly IReadOnlyDictionary<PersistenceWriteDomain, DomainQueue> _queues;
    private long _nextSequence;

    internal PersistenceWriteQueueSet(PersistenceWriteQueueOptions options = null)
    {
        options ??= new PersistenceWriteQueueOptions();
        _queues = Enum.GetValues<PersistenceWriteDomain>()
            .ToDictionary(
                domain => domain,
                domain => new DomainQueue(domain, options.GetCapacity(domain)));
    }

    internal bool TryEnqueue(
        PersistenceWriteDomain domain,
        string entityKey,
        string operation,
        object payload,
        out PersistenceWriteEnvelope envelope,
        out string rejectionReason)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (string.IsNullOrWhiteSpace(entityKey))
        {
            throw new ArgumentException("持久化写入实体键不能为空。", nameof(entityKey));
        }

        if (string.IsNullOrWhiteSpace(operation))
        {
            throw new ArgumentException("持久化写入操作名不能为空。", nameof(operation));
        }

        return _queues[domain].TryEnqueue(
            entityKey.Trim(),
            operation.Trim(),
            payload,
            () => Interlocked.Increment(ref _nextSequence),
            out envelope,
            out rejectionReason);
    }

    internal bool TryEnqueueOrCoalesce(
        PersistenceWriteDomain domain,
        string entityKey,
        string operation,
        object payload,
        Func<PersistenceWriteEnvelope, bool> canSupersede,
        out PersistenceWriteEnvelope envelope,
        out PersistenceWriteEnvelope supersededEnvelope,
        out string rejectionReason)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(canSupersede);
        if (string.IsNullOrWhiteSpace(entityKey))
        {
            throw new ArgumentException("持久化写入实体键不能为空。", nameof(entityKey));
        }

        if (string.IsNullOrWhiteSpace(operation))
        {
            throw new ArgumentException("持久化写入操作名不能为空。", nameof(operation));
        }

        return _queues[domain].TryEnqueueOrCoalesce(
            entityKey.Trim(),
            operation.Trim(),
            payload,
            () => Interlocked.Increment(ref _nextSequence),
            canSupersede,
            out envelope,
            out supersededEnvelope,
            out rejectionReason);
    }

    internal PersistenceWriteEnvelope[] Snapshot(PersistenceWriteDomain domain)
    {
        return _queues[domain].Snapshot();
    }

    internal bool TryLeaseNext(PersistenceWriteDomain domain, out PersistenceWriteEnvelope envelope)
    {
        return _queues[domain].TryLeaseNext(null, out envelope);
    }

    internal bool TryLeaseNext(
        PersistenceWriteDomain domain,
        ISet<string> excludedEntityKeys,
        out PersistenceWriteEnvelope envelope)
    {
        return _queues[domain].TryLeaseNext(excludedEntityKeys, out envelope);
    }

    internal bool HasEarlierPending(PersistenceWriteDomain domain, long sequence)
    {
        return _queues[domain].HasEarlierPending(sequence);
    }

    internal bool Complete(PersistenceWriteEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return _queues[envelope.Domain].Complete(envelope);
    }

    internal bool ReleaseForRetry(PersistenceWriteEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return _queues[envelope.Domain].ReleaseForRetry(envelope);
    }

    internal int Clear(PersistenceWriteDomain domain, Action<PersistenceWriteEnvelope> onRemoved = null)
    {
        return _queues[domain].Clear(onRemoved);
    }

    internal void Visit(PersistenceWriteDomain domain, Action<PersistenceWriteEnvelope> visitor)
    {
        _queues[domain].Visit(visitor);
    }

    internal bool Any(PersistenceWriteDomain domain, Func<PersistenceWriteEnvelope, bool> predicate)
    {
        return _queues[domain].Any(predicate);
    }

    internal void StopAccepting()
    {
        foreach (DomainQueue queue in _queues.Values)
        {
            queue.StopAccepting();
        }
    }

    internal int PendingCount => _queues.Values.Sum(queue => queue.GetMetrics().Depth);

    internal PersistenceWriteQueueMetrics GetMetrics(PersistenceWriteDomain domain)
    {
        return _queues[domain].GetMetrics();
    }

    internal PersistenceWriteQueueMetrics[] GetAllMetrics()
    {
        return Enum.GetValues<PersistenceWriteDomain>()
            .Select(GetMetrics)
            .ToArray();
    }
}
