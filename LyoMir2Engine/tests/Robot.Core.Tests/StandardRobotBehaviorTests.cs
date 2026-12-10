using Robot.Core;

namespace Robot.Core.Tests;

public sealed class StandardRobotBehaviorTests
{
    [Fact]
    public void LowHealthUsesItemBeforeCombat()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig { EnableWander = false });
        var blackboard = new RobotBlackboard(1);
        var observation = Observe(
            tick: 10,
            self: Self(health: 40, healthItemCount: 1, firstHealthItemSlot: 3),
            actors: [new RobotVisibleActor(7, 11, 10, true, true)]);

        var decision = behavior.Decide(observation, ref blackboard);

        Assert.Equal(new RobotDecision(RobotDecisionKind.UseHealthItem, ItemSlot: 3), decision);
        Assert.Equal(10, blackboard.LastHealthItemTick);
    }

    [Fact]
    public void HealthItemCooldownFallsThroughToAttack()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig
        {
            HealthItemCooldownTicks = 10,
            EnableWander = false
        });
        var blackboard = new RobotBlackboard(1) { HasUsedHealthItem = true, LastHealthItemTick = 5 };
        var observation = Observe(
            tick: 10,
            self: Self(health: 10, healthItemCount: 1, firstHealthItemSlot: 2),
            actors: [new RobotVisibleActor(7, 11, 10, true, true)]);

        var decision = behavior.Decide(observation, ref blackboard);

        Assert.Equal(RobotDecisionKind.Attack, decision.Kind);
        Assert.Equal(7, decision.TargetId);
    }

    [Fact]
    public void TargetSelectionIsStableAndKeepsExistingTarget()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig { EnableWander = false });
        var blackboard = new RobotBlackboard(1);
        var actors = new[]
        {
            new RobotVisibleActor(20, 12, 10, true, true),
            new RobotVisibleActor(10, 8, 10, true, true)
        };

        var first = behavior.Decide(Observe(20, Self(), actors), ref blackboard);
        actors[0] = actors[0] with { X = 13 };
        var second = behavior.Decide(Observe(21, Self(), actors), ref blackboard);

        Assert.Equal(10, first.TargetId);
        Assert.Equal(10, second.TargetId);
        Assert.Equal(10, blackboard.TargetActorId);
    }

    [Fact]
    public void MovesToDistantTargetAndPicksUpOnlyWithoutTarget()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig { EnableWander = false });
        var blackboard = new RobotBlackboard(1);
        var item = new RobotVisibleItem(30, 10, 11, true);

        var combat = behavior.Decide(
            Observe(20, Self(), [new RobotVisibleActor(7, 14, 10, true, true)], [item]),
            ref blackboard);
        var pickup = behavior.Decide(Observe(21, Self(), items: [item]), ref blackboard);

        Assert.Equal(new RobotDecision(RobotDecisionKind.MoveToActor, 7, 14, 10), combat);
        Assert.Equal(new RobotDecision(RobotDecisionKind.PickUp, 30, 10, 11), pickup);
    }

    [Fact]
    public void SameSeedAndInputProduceSameWanderSequence()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig
        {
            WanderRadius = 5,
            WanderIntervalTicks = 2
        });
        var left = new RobotBlackboard(1234);
        var right = new RobotBlackboard(1234);
        var leftDecisions = new List<RobotDecision>();
        var rightDecisions = new List<RobotDecision>();

        for (var tick = 1; tick <= 8; tick++)
        {
            var observation = Observe(tick, Self());
            leftDecisions.Add(behavior.Decide(observation, ref left));
            rightDecisions.Add(behavior.Decide(observation, ref right));
        }

        Assert.Equal(leftDecisions, rightDecisions);
        Assert.Equal(left, right);
        Assert.NotEqual(leftDecisions[0], leftDecisions[2]);
    }

    [Fact]
    public void DisabledCapabilitiesReturnNone()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig { EnableWander = false });
        var blackboard = new RobotBlackboard(1);
        var self = Self() with { CanMove = false, CanAttack = false };

        var decision = behavior.Decide(
            Observe(20, self, [new RobotVisibleActor(7, 10, 10, true, true)]),
            ref blackboard);

        Assert.Equal(RobotDecision.None, decision);
    }

    private static RobotObservation Observe(
        long tick,
        RobotSelfState self,
        RobotVisibleActor[]? actors = null,
        RobotVisibleItem[]? items = null) =>
        new(tick, self, actors ?? [], items ?? []);

    private static RobotSelfState Self(
        int health = 100,
        int healthItemCount = 0,
        int firstHealthItemSlot = -1) =>
        new(10, 10, health, 100, healthItemCount, firstHealthItemSlot, true, true);
}