namespace Robot.Core;

public enum RobotBehaviorState
{
    Idle = 0,
    Recover = 1,
    Combat = 2,
    Loot = 3,
    Wander = 4,
    Directive = 5
}

public delegate bool RobotBehaviorNodeEvaluator(
    in RobotObservation observation,
    ref RobotBlackboard blackboard,
    out RobotDecision decision);

public sealed class RobotBehaviorNode
{
    public RobotBehaviorNode(RobotBehaviorState state, RobotBehaviorNodeEvaluator evaluator)
    {
        if (state == RobotBehaviorState.Idle)
        {
            throw new ArgumentException("Idle is reserved for the selector fallback state.", nameof(state));
        }

        State = state;
        Evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
    }

    public RobotBehaviorState State { get; }

    internal RobotBehaviorNodeEvaluator Evaluator { get; }
}

/// <summary>
/// Host-independent behavior tree selector. Nodes are evaluated in stable priority order.
/// </summary>
public sealed class RobotPrioritySelector : IRobotBehavior
{
    private readonly RobotBehaviorNode[] _nodes;

    public RobotPrioritySelector(params RobotBehaviorNode[] nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        if (nodes.Length == 0)
        {
            throw new ArgumentException("At least one behavior node is required.", nameof(nodes));
        }

        _nodes = (RobotBehaviorNode[])nodes.Clone();
        for (var index = 0; index < _nodes.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(_nodes[index]);
        }
    }

    public RobotDecision Decide(in RobotObservation observation, ref RobotBlackboard blackboard)
    {
        for (var index = 0; index < _nodes.Length; index++)
        {
            RobotBehaviorNode node = _nodes[index];
            if (!node.Evaluator(observation, ref blackboard, out RobotDecision decision))
            {
                continue;
            }

            RobotBehaviorStateMachine.Transition(ref blackboard, node.State, observation.Tick);
            blackboard.DecisionSequence++;
            return decision;
        }

        RobotBehaviorStateMachine.Transition(ref blackboard, RobotBehaviorState.Idle, observation.Tick);
        blackboard.DecisionSequence++;
        return RobotDecision.None;
    }
}

public static class RobotBehaviorStateMachine
{
    public static void Transition(ref RobotBlackboard blackboard, RobotBehaviorState nextState, long tick)
    {
        if (blackboard.CurrentState == nextState)
        {
            return;
        }

        blackboard.PreviousState = blackboard.CurrentState;
        blackboard.CurrentState = nextState;
        blackboard.StateEnteredTick = tick;
        blackboard.StateTransitionCount++;
    }
}
