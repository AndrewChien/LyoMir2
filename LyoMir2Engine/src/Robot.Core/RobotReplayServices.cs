namespace Robot.Core;

public interface IRobotClock
{
    long Tick { get; }
}

public sealed class ManualRobotClock : IRobotClock
{
    public ManualRobotClock(long initialTick = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialTick);
        Tick = initialTick;
    }

    public long Tick { get; private set; }

    public void AdvanceTo(long tick)
    {
        if (tick < Tick)
        {
            throw new ArgumentOutOfRangeException(nameof(tick), tick, "Robot clock cannot move backwards.");
        }

        Tick = tick;
    }

    public void AdvanceBy(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        Tick = checked(Tick + ticks);
    }
}

public interface IRobotRandom
{
    uint NextUInt32(ref uint state);

    int NextInt32(ref uint state, int exclusiveMax);
}

public sealed class XorShiftRobotRandom : IRobotRandom
{
    public const uint DefaultSeed = 0x9E3779B9u;

    public static XorShiftRobotRandom Shared { get; } = new();

    private XorShiftRobotRandom()
    {
    }

    public uint NextUInt32(ref uint state)
    {
        uint next = state == 0 ? DefaultSeed : state;
        next ^= next << 13;
        next ^= next >> 17;
        next ^= next << 5;
        state = next;
        return next;
    }

    public int NextInt32(ref uint state, int exclusiveMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exclusiveMax);
        return (int)(NextUInt32(ref state) % (uint)exclusiveMax);
    }
}

public readonly record struct RobotBlackboardSnapshot(int SchemaVersion, RobotBlackboard Blackboard)
{
    public const int CurrentSchemaVersion = 1;

    public static RobotBlackboardSnapshot Capture(in RobotBlackboard blackboard)
    {
        return new RobotBlackboardSnapshot(CurrentSchemaVersion, blackboard);
    }

    public RobotBlackboard Restore()
    {
        Validate();
        return Blackboard;
    }

    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported robot blackboard schema {SchemaVersion}; expected {CurrentSchemaVersion}.");
        }
    }
}

public interface IRobotBlackboardStore
{
    bool TryLoad(RobotIdentity identity, out RobotBlackboardSnapshot snapshot);

    void Save(RobotIdentity identity, in RobotBlackboardSnapshot snapshot);

    bool Remove(RobotIdentity identity);
}

public sealed class InMemoryRobotBlackboardStore : IRobotBlackboardStore
{
    private readonly Dictionary<RobotIdentity, RobotBlackboardSnapshot> _snapshots = new();
    private readonly object _gate = new();

    public bool TryLoad(RobotIdentity identity, out RobotBlackboardSnapshot snapshot)
    {
        ValidateIdentity(identity);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 81, "Robot.Core/RobotReplayServices.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return _snapshots.TryGetValue(identity, out snapshot);
            }
        }
    }

    public void Save(RobotIdentity identity, in RobotBlackboardSnapshot snapshot)
    {
        ValidateIdentity(identity);
        snapshot.Validate();
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 81, "Robot.Core/RobotReplayServices.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _snapshots[identity] = snapshot;
            }
        }
    }

    public bool Remove(RobotIdentity identity)
    {
        ValidateIdentity(identity);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 81, "Robot.Core/RobotReplayServices.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return _snapshots.Remove(identity);
            }
        }
    }

    private static void ValidateIdentity(RobotIdentity identity)
    {
        _ = new RobotIdentity(identity.Value);
    }
}
