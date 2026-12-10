namespace Robot.Core;

public readonly record struct RobotIdentity
{
    public RobotIdentity(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    public long Value { get; }

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record RobotConfiguration
{
    public const int CurrentSchemaVersion = 1;

    public RobotConfiguration(
        RobotIdentity identity,
        uint randomSeed,
        RobotBehaviorConfig? behavior = null,
        int schemaVersion = CurrentSchemaVersion)
        : this(identity, randomSeed, behavior, schemaVersion, cloneBehavior: true)
    {
    }

    private RobotConfiguration(
        RobotIdentity identity,
        uint randomSeed,
        RobotBehaviorConfig? behavior,
        int schemaVersion,
        bool cloneBehavior)
    {
        Identity = identity;
        RandomSeed = randomSeed == 0 ? XorShiftRobotRandom.DefaultSeed : randomSeed;
        RobotBehaviorConfig resolvedBehavior = behavior ?? new RobotBehaviorConfig();
        Behavior = cloneBehavior ? resolvedBehavior with { } : resolvedBehavior;
        SchemaVersion = schemaVersion;
        Validate();
    }

    public int SchemaVersion { get; }

    public RobotIdentity Identity { get; }

    public uint RandomSeed { get; }

    public RobotBehaviorConfig Behavior { get; }

    public RobotConfiguration CreateForIdentity(RobotIdentity identity, uint randomSeed)
    {
        Validate();
        return new RobotConfiguration(identity, randomSeed, Behavior, SchemaVersion, cloneBehavior: false);
    }
    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported robot configuration schema {SchemaVersion}; expected {CurrentSchemaVersion}.");
        }

        _ = new RobotIdentity(Identity.Value);
        ArgumentNullException.ThrowIfNull(Behavior);
        Behavior.Validate();
    }
}

public enum RobotLifecyclePhase
{
    Created = 0,
    Starting = 1,
    Running = 2,
    Stopping = 3,
    Stopped = 4,
    Faulted = 5
}

public readonly record struct RobotRuntimeState(
    RobotLifecyclePhase Phase,
    long LastObservedTick,
    long StartCount,
    RobotBlackboard Blackboard);

public readonly record struct RobotRuntimeSnapshot(
    int SchemaVersion,
    RobotConfiguration Configuration,
    RobotRuntimeState State)
{
    public const int CurrentSchemaVersion = 1;

    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported robot runtime schema {SchemaVersion}; expected {CurrentSchemaVersion}.");
        }

        ArgumentNullException.ThrowIfNull(Configuration);
        Configuration.Validate();
        if (!Enum.IsDefined(State.Phase))
        {
            throw new InvalidOperationException($"Unknown robot lifecycle phase {(int)State.Phase}.");
        }

        if (State.LastObservedTick < 0 || State.StartCount < 0)
        {
            throw new InvalidOperationException("Robot runtime counters cannot be negative.");
        }
    }
}

public interface IRobotRuntimeStore
{
    bool TryLoad(RobotIdentity identity, out RobotRuntimeSnapshot snapshot);

    void Save(in RobotRuntimeSnapshot snapshot);

    bool Remove(RobotIdentity identity);
}

public sealed class InMemoryRobotRuntimeStore : IRobotRuntimeStore
{
    private readonly Dictionary<RobotIdentity, RobotRuntimeSnapshot> _snapshots = new();
    private readonly object _gate = new();

    public bool TryLoad(RobotIdentity identity, out RobotRuntimeSnapshot snapshot)
    {
        _ = new RobotIdentity(identity.Value);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 82, "Robot.Core/RobotRuntime.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return _snapshots.TryGetValue(identity, out snapshot);
            }
        }
    }

    public void Save(in RobotRuntimeSnapshot snapshot)
    {
        snapshot.Validate();
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 82, "Robot.Core/RobotRuntime.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _snapshots[snapshot.Configuration.Identity] = snapshot;
            }
        }
    }

    public bool Remove(RobotIdentity identity)
    {
        _ = new RobotIdentity(identity.Value);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 82, "Robot.Core/RobotRuntime.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return _snapshots.Remove(identity);
            }
        }
    }
}

public sealed class RobotRuntime
{
    private readonly IRobotRandom _random;
    private readonly IRobotRuntimeStore? _store;
    private RuntimePolicy _policy;
    private RobotRuntimeState _state;
    private bool _restoredStateAwaitingFirstObservation;

    public RobotRuntime(
        RobotConfiguration configuration,
        IRobotRuntimeStore? store = null,
        IRobotRandom? random = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        configuration.Validate();
        _random = random ?? XorShiftRobotRandom.Shared;
        RobotConfiguration activeConfiguration = configuration with { };
        _policy = CreatePolicy(activeConfiguration);
        _store = store;
        _state = new RobotRuntimeState(
            RobotLifecyclePhase.Created,
            LastObservedTick: 0,
            StartCount: 0,
            new RobotBlackboard(activeConfiguration.RandomSeed));
    }

    public RobotConfiguration Configuration => Volatile.Read(ref _policy).Configuration;

    public RobotRuntimeState State => _state;

    public RobotBlackboard Blackboard => _state.Blackboard;

    public void Start()
    {
        if (_state.Phase is not (RobotLifecyclePhase.Created or RobotLifecyclePhase.Stopped))
        {
            throw new InvalidOperationException($"Cannot start robot from {_state.Phase}.");
        }

        _restoredStateAwaitingFirstObservation = false;
        _state = _state with { Phase = RobotLifecyclePhase.Starting };
        try
        {
            RobotConfiguration activeConfiguration = Configuration;
            if (_store is not null &&
                _store.TryLoad(activeConfiguration.Identity, out RobotRuntimeSnapshot snapshot))
            {
                snapshot.Validate();
                if (!IsPersistenceCompatible(snapshot.Configuration, activeConfiguration))
                {
                    throw new InvalidOperationException(
                        "Persisted robot identity, random seed, or schema does not match the active configuration.");
                }

                _state = snapshot.State with { Phase = RobotLifecyclePhase.Starting };
                _restoredStateAwaitingFirstObservation = true;
            }
        }
        catch
        {
            _state = _state with { Phase = RobotLifecyclePhase.Faulted };
            throw;
        }

        _state = _state with
        {
            Phase = RobotLifecyclePhase.Running,
            StartCount = checked(_state.StartCount + 1)
        };
    }

    public void ReloadBehavior(RobotBehaviorConfig behavior)
    {
        ArgumentNullException.ThrowIfNull(behavior);
        if (_state.Phase is RobotLifecyclePhase.Starting or
            RobotLifecyclePhase.Stopping or
            RobotLifecyclePhase.Faulted)
        {
            throw new InvalidOperationException($"Cannot reload robot behavior from {_state.Phase}.");
        }

        RobotConfiguration current = Configuration;
        var reloaded = new RobotConfiguration(
            current.Identity,
            current.RandomSeed,
            behavior,
            current.SchemaVersion);
        RuntimePolicy policy = CreatePolicy(reloaded);
        Volatile.Write(ref _policy, policy);
    }

    public RobotDecision Decide(in RobotObservation observation)
    {
        EnsureRunning();
        if (observation.Tick < _state.LastObservedTick)
        {
            if (!_restoredStateAwaitingFirstObservation || observation.Tick < 0)
            {
                throw new InvalidOperationException(
                    $"Observation tick {observation.Tick} precedes {_state.LastObservedTick}.");
            }

            RebaseRestoredTickState(observation.Tick);
        }

        _restoredStateAwaitingFirstObservation = false;
        RobotBlackboard blackboard = _state.Blackboard;
        IRobotBehavior behavior = Volatile.Read(ref _policy).Behavior;
        RobotDecision decision = behavior.Decide(observation, ref blackboard);
        _state = _state with
        {
            LastObservedTick = observation.Tick,
            Blackboard = blackboard
        };
        return decision;
    }

    public void Checkpoint()
    {
        EnsureRunning();
        SaveSnapshot();
    }

    public void Stop()
    {
        EnsureRunning();
        _state = _state with { Phase = RobotLifecyclePhase.Stopping };
        _state = _state with { Phase = RobotLifecyclePhase.Stopped };
        SaveSnapshot();
    }

    public void Fault()
    {
        if (_state.Phase is RobotLifecyclePhase.Stopped or RobotLifecyclePhase.Faulted)
        {
            return;
        }

        _state = _state with { Phase = RobotLifecyclePhase.Faulted };
        SaveSnapshot();
    }

    public RobotRuntimeSnapshot CaptureSnapshot()
    {
        RuntimePolicy policy = Volatile.Read(ref _policy);
        return new RobotRuntimeSnapshot(
            RobotRuntimeSnapshot.CurrentSchemaVersion,
            policy.Configuration,
            _state);
    }

    private RuntimePolicy CreatePolicy(RobotConfiguration configuration)
    {
        return new RuntimePolicy(
            configuration,
            new StandardRobotBehavior(configuration.Behavior, _random));
    }

    private static bool IsPersistenceCompatible(
        RobotConfiguration persisted,
        RobotConfiguration active)
    {
        return persisted.SchemaVersion == active.SchemaVersion &&
            persisted.Identity == active.Identity &&
            persisted.RandomSeed == active.RandomSeed;
    }

    private void SaveSnapshot()
    {
        if (_store is null)
        {
            return;
        }

        RobotRuntimeSnapshot snapshot = CaptureSnapshot();
        _store.Save(snapshot);
    }

    private void RebaseRestoredTickState(long currentTick)
    {
        long offset = currentTick - _state.LastObservedTick;
        RobotBlackboard blackboard = _state.Blackboard;
        blackboard.LastHealthItemTick = RebasePersistedTick(blackboard.LastHealthItemTick, offset);
        blackboard.LastWanderTick = RebasePersistedTick(blackboard.LastWanderTick, offset);
        blackboard.StateEnteredTick = RebasePersistedTick(blackboard.StateEnteredTick, offset);
        _state = _state with
        {
            LastObservedTick = currentTick,
            Blackboard = blackboard
        };
    }

    private static long RebasePersistedTick(long persistedTick, long offset)
    {
        long elapsedTicks = -offset;
        return persistedTick <= elapsedTicks ? 0 : persistedTick - elapsedTicks;
    }

    private void EnsureRunning()
    {
        if (_state.Phase != RobotLifecyclePhase.Running)
        {
            throw new InvalidOperationException($"Robot is {_state.Phase}, not running.");
        }
    }

    private sealed record RuntimePolicy(
        RobotConfiguration Configuration,
        IRobotBehavior Behavior);
}
