namespace Robot.Core;

public readonly record struct RobotSelfState(
    int X,
    int Y,
    int Health,
    int MaxHealth,
    int HealthItemCount,
    int FirstHealthItemSlot,
    bool CanMove,
    bool CanAttack);

public readonly record struct RobotVisibleActor(
    int Id,
    int X,
    int Y,
    bool IsAlive,
    bool IsAttackable);

public readonly record struct RobotVisibleItem(
    int Id,
    int X,
    int Y,
    bool CanPickUp);

public enum RobotDirectiveKind
{
    None = 0,
    MoveToPosition = 1,
    FollowActor = 2,
    ReturnToTown = 3
}

public readonly record struct RobotDirective(
    RobotDirectiveKind Kind,
    int TargetId = 0,
    int X = 0,
    int Y = 0,
    int StopRange = 0);

public readonly record struct RobotObservation(
    long Tick,
    RobotSelfState Self,
    ReadOnlyMemory<RobotVisibleActor> Actors,
    ReadOnlyMemory<RobotVisibleItem> Items,
    RobotDirective Directive = default);
