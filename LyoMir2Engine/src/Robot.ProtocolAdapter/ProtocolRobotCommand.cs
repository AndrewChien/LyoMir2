using Robot.Core;

namespace Robot.ProtocolAdapter;

public readonly record struct ProtocolRobotCommand(
    RobotDecisionKind Kind,
    int TargetObjectId,
    int DestinationX,
    int DestinationY,
    int InventorySlot)
{
    public static ProtocolRobotCommand FromDecision(in RobotDecision decision) =>
        new(decision.Kind, decision.TargetId, decision.X, decision.Y, decision.ItemSlot);
}