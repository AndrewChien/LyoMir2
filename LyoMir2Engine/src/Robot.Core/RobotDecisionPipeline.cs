namespace Robot.Core;

/// <summary>
/// Host-independent result of one behavior decision and its high-level intent mapping.
/// Adapters may project or transport this value, but must not reinterpret it.
/// </summary>
public readonly record struct RobotCoreDecisionResult(
    RobotDecision Decision,
    bool HasCommand,
    RobotCommand Command);

public static class RobotDecisionPipeline
{
    public static RobotCoreDecisionResult Decide(
        RobotRuntime runtime,
        IRobotPerception perception)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(perception);

        RobotDecision decision = runtime.Decide(perception.ToBehaviorObservation());
        bool hasCommand = RobotDecisionCommandMapper.TryMap(
            decision,
            perception.Tick,
            runtime.Blackboard.DecisionSequence,
            out RobotCommand command);
        if (hasCommand && !RobotCommandSemantics.IsWellFormed(command))
        {
            throw new InvalidOperationException(
                $"Robot decision mapper produced malformed {command.Kind} command.");
        }

        return new RobotCoreDecisionResult(decision, hasCommand, command);
    }
}
