using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotRuntimeTests
{
    [Fact]
    public void IdentityAndConfigurationAreValidatedAndNormalized()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RobotIdentity(0));
        Assert.Throws<InvalidOperationException>(() =>
            new RobotConfiguration(new RobotIdentity(1), 1, schemaVersion: 999));

        var behavior = new RobotBehaviorConfig { SearchRange = 20 };
        var configuration = new RobotConfiguration(new RobotIdentity(7), 0, behavior);

        Assert.Equal(7, configuration.Identity.Value);
        Assert.Equal(XorShiftRobotRandom.DefaultSeed, configuration.RandomSeed);
        Assert.Equal(20, configuration.Behavior.SearchRange);
        Assert.NotSame(behavior, configuration.Behavior);
    }

    [Fact]
    public void RuntimeEnforcesExplicitLifecycleAndMonotonicObservations()
    {
        var runtime = new RobotRuntime(Configuration(1));

        Assert.Equal(RobotLifecyclePhase.Created, runtime.State.Phase);
        Assert.Throws<InvalidOperationException>(() => runtime.Decide(Observe(1)));

        runtime.Start();
        RobotDecision decision = runtime.Decide(Observe(10));

        Assert.Equal(RobotDecisionKind.Wander, decision.Kind);
        Assert.Equal(RobotLifecyclePhase.Running, runtime.State.Phase);
        Assert.Equal(10, runtime.State.LastObservedTick);
        Assert.Equal(1, runtime.State.StartCount);
        Assert.Throws<InvalidOperationException>(() => runtime.Decide(Observe(9)));

        runtime.Stop();
        Assert.Equal(RobotLifecyclePhase.Stopped, runtime.State.Phase);
        Assert.Throws<InvalidOperationException>(() => runtime.Decide(Observe(11)));
        runtime.Start();
        Assert.Equal(2, runtime.State.StartCount);
    }

    [Fact]
    public void RuntimeStorePersistsUnifiedConfigurationLifecycleAndBlackboard()
    {
        RobotConfiguration configuration = Configuration(2);
        var store = new InMemoryRobotRuntimeStore();
        var expectedRuntime = new RobotRuntime(configuration);
        var persistedRuntime = new RobotRuntime(configuration, store);
        expectedRuntime.Start();
        persistedRuntime.Start();

        var expected = new List<RobotDecision>();
        for (var tick = 1; tick <= 8; tick++)
        {
            expected.Add(expectedRuntime.Decide(Observe(tick)));
            if (tick <= 3)
            {
                _ = persistedRuntime.Decide(Observe(tick));
            }
        }

        persistedRuntime.Stop();
        Assert.True(store.TryLoad(configuration.Identity, out RobotRuntimeSnapshot stopped));
        Assert.Equal(configuration, stopped.Configuration);
        Assert.Equal(RobotLifecyclePhase.Stopped, stopped.State.Phase);

        var restoredRuntime = new RobotRuntime(configuration, store);
        restoredRuntime.Start();
        var actual = new List<RobotDecision>();
        for (var tick = 4; tick <= 8; tick++)
        {
            actual.Add(restoredRuntime.Decide(Observe(tick)));
        }

        Assert.Equal(expected.Skip(3), actual);
        Assert.Equal(expectedRuntime.Blackboard, restoredRuntime.Blackboard);
        Assert.Equal(2, restoredRuntime.State.StartCount);
        restoredRuntime.Checkpoint();
        Assert.True(store.Remove(configuration.Identity));
    }

    [Fact]
    public void RestoredRuntimeRebasesPersistedTicksOnFirstObservationOnly()
    {
        var configuration = new RobotConfiguration(
            new RobotIdentity(5),
            0xCAFEBABE,
            new RobotBehaviorConfig
            {
                EnableItemPickup = false,
                EnableWander = false
            });
        var blackboard = new RobotBlackboard(configuration.RandomSeed)
        {
            LastHealthItemTick = 998,
            LastWanderTick = 0,
            StateEnteredTick = 995,
            CurrentState = RobotBehaviorState.Idle,
            PreviousState = RobotBehaviorState.Combat,
            StateTransitionCount = 7,
            DecisionSequence = 11
        };
        var store = new InMemoryRobotRuntimeStore();
        store.Save(new RobotRuntimeSnapshot(
            RobotRuntimeSnapshot.CurrentSchemaVersion,
            configuration,
            new RobotRuntimeState(RobotLifecyclePhase.Stopped, 1000, 3, blackboard)));
        var runtime = new RobotRuntime(configuration, store);

        runtime.Start();
        RobotDecision decision = runtime.Decide(Observe(10));

        Assert.Equal(RobotDecisionKind.None, decision.Kind);
        Assert.Equal(10, runtime.State.LastObservedTick);
        Assert.Equal(8, runtime.Blackboard.LastHealthItemTick);
        Assert.Equal(0, runtime.Blackboard.LastWanderTick);
        Assert.Equal(5, runtime.Blackboard.StateEnteredTick);
        Assert.Equal(RobotBehaviorState.Idle, runtime.Blackboard.CurrentState);
        Assert.Equal(RobotBehaviorState.Combat, runtime.Blackboard.PreviousState);
        Assert.Equal(7, runtime.Blackboard.StateTransitionCount);
        Assert.Equal(12, runtime.Blackboard.DecisionSequence);
        Assert.Equal(configuration.RandomSeed, runtime.Blackboard.RandomState);
        Assert.Equal(4, runtime.State.StartCount);
        Assert.Throws<InvalidOperationException>(() => runtime.Decide(Observe(9)));
    }

    [Fact]
    public void RuntimeRejectsSnapshotFromDifferentConfiguration()
    {
        var store = new InMemoryRobotRuntimeStore();
        RobotConfiguration original = Configuration(3, seed: 10);
        var originalRuntime = new RobotRuntime(original, store);
        originalRuntime.Start();
        originalRuntime.Stop();

        var changed = new RobotConfiguration(original.Identity, 11, original.Behavior);
        var changedRuntime = new RobotRuntime(changed, store);

        Assert.Throws<InvalidOperationException>(() => changedRuntime.Start());
        Assert.Equal(RobotLifecyclePhase.Faulted, changedRuntime.State.Phase);
    }

    [Fact]
    public void RuntimeSnapshotRejectsUnknownSchemaAndNegativeCounters()
    {
        RobotConfiguration configuration = Configuration(4);
        var unknown = new RobotRuntimeSnapshot(
            999,
            configuration,
            new RobotRuntimeState(RobotLifecyclePhase.Stopped, 0, 0, new RobotBlackboard(1)));
        var invalidCounters = new RobotRuntimeSnapshot(
            RobotRuntimeSnapshot.CurrentSchemaVersion,
            configuration,
            new RobotRuntimeState(RobotLifecyclePhase.Stopped, -1, 0, new RobotBlackboard(1)));

        Assert.Throws<InvalidOperationException>(() => unknown.Validate());
        Assert.Throws<InvalidOperationException>(() => invalidCounters.Validate());
        var unknownPhase = new RobotRuntimeSnapshot(
            RobotRuntimeSnapshot.CurrentSchemaVersion,
            configuration,
            new RobotRuntimeState((RobotLifecyclePhase)999, 0, 0, new RobotBlackboard(1)));
        Assert.Throws<InvalidOperationException>(() => unknownPhase.Validate());
    }

    private static RobotConfiguration Configuration(long id, uint seed = 1234)
    {
        return new RobotConfiguration(
            new RobotIdentity(id),
            seed,
            new RobotBehaviorConfig { WanderIntervalTicks = 1, WanderRadius = 3 });
    }

    private static RobotObservation Observe(long tick)
    {
        return new RobotObservation(
            tick,
            new RobotSelfState(10, 10, 100, 100, 0, -1, true, true),
            ReadOnlyMemory<RobotVisibleActor>.Empty,
            ReadOnlyMemory<RobotVisibleItem>.Empty);
    }
}
