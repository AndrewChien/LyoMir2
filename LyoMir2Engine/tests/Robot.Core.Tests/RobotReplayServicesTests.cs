using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotReplayServicesTests
{
    [Fact]
    public void ManualClockIsMonotonicAndRejectsOverflow()
    {
        var clock = new ManualRobotClock(10);

        clock.AdvanceBy(5);
        clock.AdvanceTo(20);

        Assert.Equal(20, clock.Tick);
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.AdvanceTo(19));
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.AdvanceBy(-1));
        var maximumClock = new ManualRobotClock(long.MaxValue);
        Assert.Throws<OverflowException>(() => maximumClock.AdvanceBy(1));
    }

    [Fact]
    public void XorShiftRandomHasExplicitReplayableState()
    {
        uint firstState = 123456u;
        uint secondState = 123456u;
        var first = new uint[8];
        var second = new uint[8];

        for (var index = 0; index < first.Length; index++)
        {
            first[index] = XorShiftRobotRandom.Shared.NextUInt32(ref firstState);
            second[index] = XorShiftRobotRandom.Shared.NextUInt32(ref secondState);
        }

        Assert.Equal(first, second);
        Assert.Equal(firstState, secondState);
        uint zeroState = 0;
        uint defaultState = XorShiftRobotRandom.DefaultSeed;
        Assert.Equal(
            XorShiftRobotRandom.Shared.NextUInt32(ref defaultState),
            XorShiftRobotRandom.Shared.NextUInt32(ref zeroState));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => XorShiftRobotRandom.Shared.NextInt32(ref firstState, 0));
    }

    [Fact]
    public void StandardBehaviorUsesInjectedRandomWithoutOwningGlobalState()
    {
        var random = new RecordingRandom();
        var behavior = new StandardRobotBehavior(
            new RobotBehaviorConfig { WanderIntervalTicks = 1, WanderRadius = 2 },
            random);
        var blackboard = new RobotBlackboard(7);

        RobotDecision decision = behavior.Decide(Observe(1), ref blackboard);

        Assert.Equal(RobotDecisionKind.Wander, decision.Kind);
        Assert.Equal(2, random.CallCount);
        Assert.Equal(9u, blackboard.RandomState);
    }

    [Fact]
    public void BlackboardStoreRoundTripsVersionedValueSnapshots()
    {
        var store = new InMemoryRobotBlackboardStore();
        var blackboard = new RobotBlackboard(42)
        {
            TargetActorId = 7,
            DecisionSequence = 8,
            CurrentState = RobotBehaviorState.Combat
        };
        RobotBlackboardSnapshot snapshot = RobotBlackboardSnapshot.Capture(blackboard);

        store.Save(new RobotIdentity(1001), snapshot);
        blackboard.TargetActorId = 99;

        Assert.True(store.TryLoad(new RobotIdentity(1001), out RobotBlackboardSnapshot loaded));
        RobotBlackboard restored = loaded.Restore();
        Assert.Equal(7, restored.TargetActorId);
        Assert.Equal(8, restored.DecisionSequence);
        Assert.Equal(RobotBehaviorState.Combat, restored.CurrentState);
        Assert.True(store.Remove(new RobotIdentity(1001)));
        Assert.False(store.TryLoad(new RobotIdentity(1001), out _));
    }

    [Fact]
    public void BlackboardStoreRejectsInvalidIdentityAndSchema()
    {
        var store = new InMemoryRobotBlackboardStore();
        var unsupported = new RobotBlackboardSnapshot(999, new RobotBlackboard(1));

        Assert.Throws<ArgumentOutOfRangeException>(() => store.TryLoad(default, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.Save(default, RobotBlackboardSnapshot.Capture(new RobotBlackboard(1))));
        Assert.Throws<InvalidOperationException>(() => store.Save(new RobotIdentity(1), unsupported));
        Assert.Throws<InvalidOperationException>(() => unsupported.Restore());
    }

    [Fact]
    public void SavedBlackboardAndClockReplayTheSameFutureDecisions()
    {
        var config = new RobotBehaviorConfig { WanderIntervalTicks = 1, WanderRadius = 4 };
        var liveBehavior = new StandardRobotBehavior(config);
        var replayBehavior = new StandardRobotBehavior(config);
        var store = new InMemoryRobotBlackboardStore();
        var liveClock = new ManualRobotClock();
        var liveBlackboard = new RobotBlackboard(0x12345678u);

        for (var tick = 1; tick <= 3; tick++)
        {
            liveClock.AdvanceTo(tick);
            _ = liveBehavior.Decide(Observe(liveClock.Tick), ref liveBlackboard);
        }

        store.Save(new RobotIdentity(77), RobotBlackboardSnapshot.Capture(liveBlackboard));
        var expected = new List<RobotDecision>();
        for (var tick = 4; tick <= 8; tick++)
        {
            liveClock.AdvanceTo(tick);
            expected.Add(liveBehavior.Decide(Observe(liveClock.Tick), ref liveBlackboard));
        }

        Assert.True(store.TryLoad(new RobotIdentity(77), out RobotBlackboardSnapshot checkpoint));
        RobotBlackboard replayBlackboard = checkpoint.Restore();
        var replayClock = new ManualRobotClock(3);
        var actual = new List<RobotDecision>();
        for (var tick = 4; tick <= 8; tick++)
        {
            replayClock.AdvanceTo(tick);
            actual.Add(replayBehavior.Decide(Observe(replayClock.Tick), ref replayBlackboard));
        }

        Assert.Equal(expected, actual);
        Assert.Equal(liveBlackboard, replayBlackboard);
    }

    private static RobotObservation Observe(long tick)
    {
        return new RobotObservation(
            tick,
            new RobotSelfState(
                X: 50,
                Y: 50,
                Health: 100,
                MaxHealth: 100,
                CanMove: true,
                CanAttack: true,
                HealthItemCount: 0,
                FirstHealthItemSlot: -1),
            ReadOnlyMemory<RobotVisibleActor>.Empty,
            ReadOnlyMemory<RobotVisibleItem>.Empty);
    }

    private sealed class RecordingRandom : IRobotRandom
    {
        public int CallCount { get; private set; }

        public uint NextUInt32(ref uint state)
        {
            CallCount++;
            state++;
            return state;
        }

        public int NextInt32(ref uint state, int exclusiveMax)
        {
            return (int)(NextUInt32(ref state) % (uint)exclusiveMax);
        }
    }
}
