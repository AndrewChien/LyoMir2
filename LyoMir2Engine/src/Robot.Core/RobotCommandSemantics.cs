namespace Robot.Core;

/// <summary>
/// Defines the host-independent field meaning of every high-level robot intent.
/// World execution and wire encoding may add host-specific validation, but cannot
/// change this shape or reinterpret fields.
/// </summary>
public static class RobotCommandSemantics
{
    public static bool IsWellFormed(in RobotCommand command)
    {
        if (command.Tick < 0 || command.Sequence <= 0)
        {
            return false;
        }

        return command.Kind switch
        {
            RobotCommandKind.Move =>
                IsTarget(command.TargetId) &&
                IsCoordinate(command.X) &&
                IsCoordinate(command.Y) &&
                command.SkillId == 0 &&
                command.ItemSlot == -1,
            RobotCommandKind.Attack =>
                IsRequiredTarget(command.TargetId) &&
                HasNoPositionSkillOrItem(command),
            RobotCommandKind.CastSkill =>
                IsTarget(command.TargetId) &&
                IsCoordinate(command.X) &&
                IsCoordinate(command.Y) &&
                command.SkillId > 0 &&
                command.ItemSlot == -1,
            RobotCommandKind.PickUp =>
                IsTarget(command.TargetId) &&
                IsCoordinate(command.X) &&
                IsCoordinate(command.Y) &&
                command.SkillId == 0 &&
                command.ItemSlot == -1,
            RobotCommandKind.UseItem =>
                IsTarget(command.TargetId) &&
                command.X == 0 &&
                command.Y == 0 &&
                command.SkillId == 0 &&
                command.ItemSlot >= 0,
            RobotCommandKind.Interact =>
                IsRequiredTarget(command.TargetId) &&
                HasNoPositionSkillOrItem(command),
            RobotCommandKind.ReturnToTown =>
                command.TargetId == 0 &&
                command.X == 0 &&
                command.Y == 0 &&
                command.SkillId == 0 &&
                command.ItemSlot >= -1,
            _ => false
        };
    }

    private static bool HasNoPositionSkillOrItem(in RobotCommand command)
    {
        return command.X == 0 &&
            command.Y == 0 &&
            command.SkillId == 0 &&
            command.ItemSlot == -1;
    }

    private static bool IsTarget(int targetId) => targetId >= 0;

    private static bool IsRequiredTarget(int targetId) => targetId > 0;

    private static bool IsCoordinate(int coordinate) => coordinate >= 0;
}
