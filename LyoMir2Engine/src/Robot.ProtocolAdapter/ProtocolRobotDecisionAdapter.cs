using Robot.Core;

namespace Robot.ProtocolAdapter;

public sealed class ProtocolRobotDecisionAdapter
{
    private readonly RobotRuntime _runtime;

    public ProtocolRobotDecisionAdapter(RobotRuntime runtime)
    {
        _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    }

    public RobotConfiguration Configuration => _runtime.Configuration;

    public RobotRuntimeState State => _runtime.State;

    public RobotBlackboard Blackboard => _runtime.Blackboard;

    public ProtocolRobotCommand Decide(in RobotObservation observation)
    {
        return ProtocolRobotCommand.FromDecision(_runtime.Decide(observation));
    }

    public ProtocolRobotDecisionResult Decide(IRobotPerception perception)
    {
        RobotCoreDecisionResult core = RobotDecisionPipeline.Decide(_runtime, perception);
        return new ProtocolRobotDecisionResult(core);
    }
}