namespace GameSvr.Simulation;

/// <summary>
/// Script-originated mutations are represented only by stable entity handles and scalar payloads.
/// No ECS entity, query, component reference, span, delegate, or domain object crosses this boundary.
/// </summary>
public enum MonsterScriptCommandKind : byte
{
    SetPosition = 1,
    SetMovement = 2,
    SetHealth = 3,
    ChangeHealth = 4,
    SetCombat = 5,
    SetTarget = 6,
    SetAiState = 7,
    SetCooldown = 8,
    SetStatus = 9
}

public readonly record struct MonsterScriptCommandData(
    MonsterScriptCommandKind Kind,
    int Value0,
    int Value1,
    int Value2,
    int Value3,
    int Value4,
    uint UnsignedValue,
    byte ByteValue)
{
    public static MonsterScriptCommandData Position(int x, int y, byte direction) =>
        new(MonsterScriptCommandKind.SetPosition, x, y, 0, 0, 0, 0, direction);

    public static MonsterScriptCommandData Movement(int destinationX, int destinationY, int speed, int nextMoveTick) =>
        new(MonsterScriptCommandKind.SetMovement, destinationX, destinationY, speed, nextMoveTick, 0, 0, 0);

    public static MonsterScriptCommandData Health(int current, int maximum) =>
        new(MonsterScriptCommandKind.SetHealth, current, maximum, 0, 0, 0, 0, 0);

    public static MonsterScriptCommandData HealthDelta(int delta) =>
        new(MonsterScriptCommandKind.ChangeHealth, delta, 0, 0, 0, 0, 0, 0);

    public static MonsterScriptCommandData Combat(int attack, int defense, int magicDefense, int accuracy, int agility) =>
        new(MonsterScriptCommandKind.SetCombat, attack, defense, magicDefense, accuracy, agility, 0, 0);

    public static MonsterScriptCommandData Target(int targetExternalObjectId) =>
        new(MonsterScriptCommandKind.SetTarget, targetExternalObjectId, 0, 0, 0, 0, 0, 0);

    public static MonsterScriptCommandData AiState(int nextThinkTick, int thinkInterval, int flags, uint randomState) =>
        new(MonsterScriptCommandKind.SetAiState, nextThinkTick, thinkInterval, flags, 0, 0, randomState, 0);

    public static MonsterScriptCommandData Cooldown(int attackRemainingMilliseconds, int skillRemainingMilliseconds, byte readyFlags) =>
        new(MonsterScriptCommandKind.SetCooldown, attackRemainingMilliseconds, skillRemainingMilliseconds, 0, 0, 0, 0, readyFlags);

    public static MonsterScriptCommandData Status(uint flags) =>
        new(MonsterScriptCommandKind.SetStatus, 0, 0, 0, 0, 0, flags, 0);
}

public readonly record struct MonsterScriptCommandPlaybackResult(
    int Applied,
    int Rejected,
    int Stale,
    int Remaining,
    long FirstSequence,
    long LastSequence)
{
    public int Processed => Applied + Rejected + Stale;
}

public readonly record struct MonsterScriptCommandBufferMetrics(
    int Pending,
    int Capacity,
    long Enqueued,
    long Rejected,
    long Dequeued,
    long Cleared);

/// <summary>
/// Strictly bounded MPSC FIFO. Producers only append immutable scalar commands; the world owner is the sole consumer.
/// </summary>
public sealed class MonsterScriptCommandBuffer
{
    private readonly object _sync = new();
    private readonly MonsterScriptCommand[] _commands;
    private int _head;
    private int _tail;
    private int _count;
    private long _nextSequence;
    private long _enqueued;
    private long _rejected;
    private long _dequeued;
    private long _cleared;
    private bool _stopped;

    public MonsterScriptCommandBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _commands = new MonsterScriptCommand[capacity];
    }

    public int Capacity => _commands.Length;

    public int Count
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _count;
                }
            }
        }
    }

    public MonsterScriptCommandBufferMetrics Metrics
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new MonsterScriptCommandBufferMetrics(
                        _count,
                        _commands.Length,
                        _enqueued,
                        _rejected,
                        _dequeued,
                        _cleared);
                }
            }
        }
    }

    public bool TryEnqueue(EntityId entity, in MonsterScriptCommandData data)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_stopped || !entity.IsValid || _count >= _commands.Length)
                {
                    _rejected++;
                    return false;
                }

                long sequence = ++_nextSequence;
                _commands[_tail] = new MonsterScriptCommand(sequence, entity, data);
                _tail = (_tail + 1) % _commands.Length;
                _count++;
                _enqueued++;
                return true;
            }
        }
    }

    public int Clear()
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return ClearCore();
            }
        }
    }

    public int Stop()
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _stopped = true;
                return ClearCore();
            }
        }
    }

    internal bool TryDequeue(out MonsterScriptCommand command)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 64, "GameSvr.Simulation/MonsterScriptCommandBuffer.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_count == 0)
                {
                    command = default;
                    return false;
                }

                command = _commands[_head];
                _commands[_head] = default;
                _head = (_head + 1) % _commands.Length;
                _count--;
                _dequeued++;
                return true;
            }
        }
    }

    private int ClearCore()
    {
        int cleared = _count;
        if (cleared == 0)
        {
            return 0;
        }

        if (_head < _tail)
        {
            _commands.AsSpan(_head, cleared).Clear();
        }
        else
        {
            int firstLength = _commands.Length - _head;
            _commands.AsSpan(_head, firstLength).Clear();
            if (_tail > 0)
            {
                _commands.AsSpan(0, _tail).Clear();
            }
        }

        _head = 0;
        _tail = 0;
        _count = 0;
        _cleared += cleared;
        return cleared;
    }
}

internal readonly record struct MonsterScriptCommand(
    long Sequence,
    EntityId Entity,
    MonsterScriptCommandData Data);

internal enum MonsterScriptCommandApplyStatus : byte
{
    Applied = 1,
    Rejected = 2,
    Stale = 3
}
