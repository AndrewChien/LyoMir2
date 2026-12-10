namespace Robot.Core;

public enum RobotCommandKind
{
    Move = 1,
    Attack = 2,
    CastSkill = 3,
    PickUp = 4,
    UseItem = 5,
    Interact = 6,
    ReturnToTown = 7
}

public readonly record struct RobotCommand(
    RobotCommandKind Kind,
    long Tick,
    long Sequence,
    int TargetId = 0,
    int X = 0,
    int Y = 0,
    int SkillId = 0,
    int ItemSlot = -1)
{
    public static RobotCommand Move(long tick, long sequence, int x, int y, int targetId = 0)
    {
        return new RobotCommand(RobotCommandKind.Move, tick, sequence, targetId, x, y);
    }

    public static RobotCommand Attack(long tick, long sequence, int targetId)
    {
        return new RobotCommand(RobotCommandKind.Attack, tick, sequence, targetId);
    }

    public static RobotCommand CastSkill(long tick, long sequence, int skillId, int targetId, int x, int y)
    {
        return new RobotCommand(RobotCommandKind.CastSkill, tick, sequence, targetId, x, y, skillId);
    }

    public static RobotCommand PickUp(long tick, long sequence, int targetId, int x, int y)
    {
        return new RobotCommand(RobotCommandKind.PickUp, tick, sequence, targetId, x, y);
    }

    public static RobotCommand UseItem(long tick, long sequence, int itemSlot, int targetId = 0)
    {
        return new RobotCommand(RobotCommandKind.UseItem, tick, sequence, targetId, ItemSlot: itemSlot);
    }

    public static RobotCommand Interact(long tick, long sequence, int targetId)
    {
        return new RobotCommand(RobotCommandKind.Interact, tick, sequence, targetId);
    }

    public static RobotCommand ReturnToTown(long tick, long sequence, int itemSlot = -1)
    {
        return new RobotCommand(RobotCommandKind.ReturnToTown, tick, sequence, ItemSlot: itemSlot);
    }
}

/// <summary>
/// Host boundary for high-level robot intents. Returning false applies backpressure;
/// the behavior core never executes world or transport side effects directly.
/// </summary>
public interface IRobotCommandSink
{
    bool TrySubmit(in RobotCommand command);
}

public static class RobotDecisionCommandMapper
{
    public static bool TryMap(in RobotDecision decision, long tick, long sequence, out RobotCommand command)
    {
        switch (decision.Kind)
        {
            case RobotDecisionKind.UseHealthItem:
                command = RobotCommand.UseItem(tick, sequence, decision.ItemSlot);
                return true;
            case RobotDecisionKind.Attack:
                command = RobotCommand.Attack(tick, sequence, decision.TargetId);
                return true;
            case RobotDecisionKind.MoveToActor:
            case RobotDecisionKind.MoveToItem:
                command = RobotCommand.Move(tick, sequence, decision.X, decision.Y, decision.TargetId);
                return true;
            case RobotDecisionKind.Wander:
            case RobotDecisionKind.MoveToPosition:
                command = RobotCommand.Move(tick, sequence, decision.X, decision.Y, decision.TargetId);
                return true;
            case RobotDecisionKind.PickUp:
                command = RobotCommand.PickUp(tick, sequence, decision.TargetId, decision.X, decision.Y);
                return true;
            case RobotDecisionKind.ReturnToTown:
                command = RobotCommand.ReturnToTown(tick, sequence, decision.ItemSlot);
                return true;
            default:
                command = default;
                return false;
        }
    }

    public static bool TrySubmit(
        this IRobotCommandSink sink,
        in RobotDecision decision,
        long tick,
        long sequence)
    {
        ArgumentNullException.ThrowIfNull(sink);
        return !TryMap(decision, tick, sequence, out RobotCommand command) || sink.TrySubmit(command);
    }
}
