using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotBehaviorTreeTests
{
    [Fact]
    public void PrioritySelectorStopsAtFirstSuccessfulNode()
    {
        var calls = new List<string>();
        var selector = new RobotPrioritySelector(
            new RobotBehaviorNode(RobotBehaviorState.Recover, First),
            new RobotBehaviorNode(RobotBehaviorState.Combat, Second),
            new RobotBehaviorNode(RobotBehaviorState.Loot, Third));
        var blackboard = new RobotBlackboard(1);
        RobotObservation observation = Observe(10);

        RobotDecision decision = selector.Decide(observation, ref blackboard);

        Assert.Equal(RobotDecisionKind.Attack, decision.Kind);
        Assert.Equal(["first", "second"], calls);
        Assert.Equal(RobotBehaviorState.Combat, blackboard.CurrentState);
        Assert.Equal(10, blackboard.StateEnteredTick);
        Assert.Equal(1, blackboard.StateTransitionCount);
        Assert.Equal(1, blackboard.DecisionSequence);
        return;

        bool First(in RobotObservation _observation, ref RobotBlackboard _blackboard, out RobotDecision result)
        {
            calls.Add("first");
            result = RobotDecision.None;
            return false;
        }

        bool Second(in RobotObservation _observation, ref RobotBlackboard _blackboard, out RobotDecision result)
        {
            calls.Add("second");
            result = new RobotDecision(RobotDecisionKind.Attack, TargetId: 7);
            return true;
        }

        bool Third(in RobotObservation _observation, ref RobotBlackboard _blackboard, out RobotDecision result)
        {
            calls.Add("third");
            result = RobotDecision.None;
            return true;
        }
    }

    [Fact]
    public void StateMachineTracksOnlyActualTransitions()
    {
        var selector = new RobotPrioritySelector(
            new RobotBehaviorNode(RobotBehaviorState.Wander, AlwaysWander));
        var blackboard = new RobotBlackboard(1);

        selector.Decide(Observe(5), ref blackboard);
        selector.Decide(Observe(6), ref blackboard);
        RobotBehaviorStateMachine.Transition(ref blackboard, RobotBehaviorState.Idle, 7);

        Assert.Equal(RobotBehaviorState.Idle, blackboard.CurrentState);
        Assert.Equal(RobotBehaviorState.Wander, blackboard.PreviousState);
        Assert.Equal(7, blackboard.StateEnteredTick);
        Assert.Equal(2, blackboard.StateTransitionCount);
        Assert.Equal(2, blackboard.DecisionSequence);
    }

    [Fact]
    public void StandardBehaviorTransitionsAcrossRecoverCombatLootWanderAndIdle()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig
        {
            HealthItemCooldownTicks = 100,
            WanderIntervalTicks = 1
        });
        var blackboard = new RobotBlackboard(123);
        RobotSelfState healthy = Self();

        RobotDecision recover = behavior.Decide(Observe(1, Self(health: 10, healthItems: 1), actors: [Actor(9)]), ref blackboard);
        RobotDecision combat = behavior.Decide(Observe(2, healthy, actors: [Actor(9)]), ref blackboard);
        RobotDecision loot = behavior.Decide(Observe(3, healthy, items: [new RobotVisibleItem(20, 10, 10, true)]), ref blackboard);
        RobotDecision wander = behavior.Decide(Observe(4, healthy), ref blackboard);
        RobotDecision idle = behavior.Decide(Observe(5, healthy with { CanMove = false, CanAttack = false }), ref blackboard);

        Assert.Equal(RobotDecisionKind.UseHealthItem, recover.Kind);
        Assert.Equal(RobotDecisionKind.Attack, combat.Kind);
        Assert.Equal(RobotDecisionKind.PickUp, loot.Kind);
        Assert.Equal(RobotDecisionKind.Wander, wander.Kind);
        Assert.Equal(RobotDecisionKind.None, idle.Kind);
        Assert.Equal(RobotBehaviorState.Idle, blackboard.CurrentState);
        Assert.Equal(RobotBehaviorState.Wander, blackboard.PreviousState);
        Assert.Equal(5, blackboard.StateTransitionCount);
        Assert.Equal(5, blackboard.DecisionSequence);
    }

    [Fact]
    public void SelectorDefensivelyCopiesNodeArray()
    {
        var nodes = new[]
        {
            new RobotBehaviorNode(RobotBehaviorState.Combat, AlwaysAttack)
        };
        var selector = new RobotPrioritySelector(nodes);
        nodes[0] = new RobotBehaviorNode(RobotBehaviorState.Loot, AlwaysWander);
        var blackboard = new RobotBlackboard(1);

        RobotDecision decision = selector.Decide(Observe(1), ref blackboard);

        Assert.Equal(RobotDecisionKind.Attack, decision.Kind);
        Assert.Equal(RobotBehaviorState.Combat, blackboard.CurrentState);
    }

    private static bool AlwaysAttack(in RobotObservation _observation, ref RobotBlackboard _blackboard, out RobotDecision decision)
    {
        decision = new RobotDecision(RobotDecisionKind.Attack, TargetId: 1);
        return true;
    }

    private static bool AlwaysWander(in RobotObservation _observation, ref RobotBlackboard _blackboard, out RobotDecision decision)
    {
        decision = new RobotDecision(RobotDecisionKind.Wander, X: 1, Y: 1);
        return true;
    }

    private static RobotObservation Observe(
        long tick,
        RobotSelfState? self = null,
        RobotVisibleActor[]? actors = null,
        RobotVisibleItem[]? items = null)
    {
        return new RobotObservation(tick, self ?? Self(), actors ?? [], items ?? []);
    }

    private static RobotSelfState Self(int health = 100, int healthItems = 0)
    {
        return new RobotSelfState(10, 10, health, 100, healthItems, healthItems > 0 ? 0 : -1, true, true);
    }

    private static RobotVisibleActor Actor(int id)
    {
        return new RobotVisibleActor(id, 10, 10, true, true);
    }
}
