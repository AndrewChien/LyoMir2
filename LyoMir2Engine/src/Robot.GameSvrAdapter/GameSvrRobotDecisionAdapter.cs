using Robot.Core;

namespace Robot.GameSvrAdapter;

public sealed class GameSvrRobotDecisionAdapter
{
    private readonly RobotRuntime _runtime;

    public GameSvrRobotDecisionAdapter(RobotRuntime runtime)
    {
        _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    }

    public RobotConfiguration Configuration => _runtime.Configuration;

    public RobotRuntimeState State => _runtime.State;

    public RobotBlackboard Blackboard => _runtime.Blackboard;

    public GameSvrRobotCommand Decide(in RobotObservation observation)
    {
        return GameSvrRobotCommand.FromDecision(_runtime.Decide(observation));
    }

    public GameSvrRobotDecisionResult Decide(IRobotPerception perception)
    {
        RobotCoreDecisionResult core = RobotDecisionPipeline.Decide(_runtime, perception);
        return new GameSvrRobotDecisionResult(core);
    }

    public GameSvrRobotDecisionResult DecideAndSubmit(
        IRobotPerception perception,
        IRobotCommandSink sink,
        out bool submitted)
    {
        ArgumentNullException.ThrowIfNull(sink);
        GameSvrRobotDecisionResult result = Decide(perception);
        submitted = !result.HasCommand || sink.TrySubmit(result.Command);
        return result;
    }
}
