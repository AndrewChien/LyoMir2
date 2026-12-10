using Robot.Core;

namespace Robot.GameSvrAdapter;

public readonly record struct GameSvrRobotCommand(
    RobotDecisionKind Kind,
    int TargetRuntimeId,
    int X,
    int Y,
    int BagSlot)
{
    public static GameSvrRobotCommand FromDecision(in RobotDecision decision) =>
        new(decision.Kind, decision.TargetId, decision.X, decision.Y, decision.ItemSlot);
}