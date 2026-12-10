using Robot.Core;

namespace Robot.ProtocolAdapter;

public readonly record struct ProtocolRobotDecisionResult(RobotCoreDecisionResult Core)
{
    public ProtocolRobotDecisionResult(
        ProtocolRobotCommand decision,
        bool hasCommand,
        RobotCommand command)
        : this(new RobotCoreDecisionResult(
            new RobotDecision(
                decision.Kind,
                decision.TargetObjectId,
                decision.DestinationX,
                decision.DestinationY,
                decision.InventorySlot),
            hasCommand,
            command))
    {
    }

    public ProtocolRobotCommand Decision => ProtocolRobotCommand.FromDecision(Core.Decision);

    public bool HasCommand => Core.HasCommand;

    public RobotCommand Command => Core.Command;
}
