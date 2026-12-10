namespace Robot.Core;

public enum RobotDecisionKind
{
    None = 0,
    UseHealthItem = 1,
    Attack = 2,
    MoveToActor = 3,
    PickUp = 4,
    MoveToItem = 5,
    Wander = 6,
    MoveToPosition = 7,
    ReturnToTown = 8
}

public readonly record struct RobotDecision(
    RobotDecisionKind Kind,
    int TargetId = 0,
    int X = 0,
    int Y = 0,
    int ItemSlot = -1)
{
    public static RobotDecision None => new(RobotDecisionKind.None);
}