using System.Text;
using Robot.Core;
using SystemModule;

namespace Robot.ProtocolAdapter;

public sealed class ProtocolRobotCommandEncoder
{
    static ProtocolRobotCommandEncoder()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public bool TryEncode(
        in RobotCommand command,
        IRobotPerception perception,
        out ProtocolWireMessage message)
    {
        ArgumentNullException.ThrowIfNull(perception);
        if (!RobotCommandSemantics.IsWellFormed(command))
        {
            message = default;
            return false;
        }

        ClientPacket? packet = command.Kind switch
        {
            RobotCommandKind.Move => EncodeMove(command, perception),
            RobotCommandKind.Attack => EncodeAttack(command, perception),
            RobotCommandKind.CastSkill => EncodeSkill(command, perception),
            RobotCommandKind.PickUp => EncodePickUp(command, perception),
            RobotCommandKind.UseItem => EncodeItem(command, perception, requireTownReturn: false),
            RobotCommandKind.Interact => EncodeInteract(command, perception),
            RobotCommandKind.ReturnToTown => EncodeItem(command, perception, requireTownReturn: true),
            _ => null
        };

        if (packet is null)
        {
            message = default;
            return false;
        }

        message = new ProtocolWireMessage(
            packet.Ident,
            packet.Recog,
            packet.Param,
            packet.Tag,
            packet.Series,
            EDcode.EncodeMessage(packet));
        return true;
    }

    private static ClientPacket? EncodeMove(in RobotCommand command, IRobotPerception perception)
    {
        if (!IsCoordinate(command.X) || !IsCoordinate(command.Y) || !perception.Self.CanMove)
        {
            return null;
        }

        int stepX = perception.Self.X + Math.Sign(command.X - perception.Self.X);
        int stepY = perception.Self.Y + Math.Sign(command.Y - perception.Self.Y);
        if (stepX == perception.Self.X && stepY == perception.Self.Y ||
            !IsCoordinate(stepX) ||
            !IsCoordinate(stepY))
        {
            return null;
        }

        int direction = GetDirection(perception.Self.X, perception.Self.Y, stepX, stepY);
        return Grobal2.MakeDefaultMsg(
            Grobal2.CM_WALK,
            HUtil32.MakeLong(stepX, stepY),
            0,
            direction,
            0);
    }

    private static ClientPacket? EncodeAttack(in RobotCommand command, IRobotPerception perception)
    {
        if (!perception.Self.CanAttack ||
            !TryFindActor(perception.VisibleActors.Span, command.TargetId, out RobotVisibleActor target) ||
            !target.IsAlive ||
            !target.IsAttackable ||
            !IsCoordinate(perception.Self.X) ||
            !IsCoordinate(perception.Self.Y))
        {
            return null;
        }

        int direction = GetDirection(perception.Self.X, perception.Self.Y, target.X, target.Y);
        return Grobal2.MakeDefaultMsg(
            Grobal2.CM_HIT,
            HUtil32.MakeLong(perception.Self.X, perception.Self.Y),
            0,
            direction,
            0);
    }

    private static ClientPacket? EncodeSkill(in RobotCommand command, IRobotPerception perception)
    {
        if (command.SkillId is <= 0 or > ushort.MaxValue)
        {
            return null;
        }

        int targetX = command.X;
        int targetY = command.Y;
        if (command.TargetId != 0)
        {
            if (!TryFindActor(perception.VisibleActors.Span, command.TargetId, out RobotVisibleActor target) ||
                !target.IsAlive)
            {
                return null;
            }

            if (targetX == 0 && targetY == 0)
            {
                targetX = target.X;
                targetY = target.Y;
            }
        }

        if (!IsCoordinate(targetX) || !IsCoordinate(targetY))
        {
            return null;
        }

        return Grobal2.MakeDefaultMsg(
            Grobal2.CM_SPELL,
            HUtil32.MakeLong(targetX, targetY),
            LowWord(command.TargetId),
            command.SkillId,
            HighWord(command.TargetId));
    }

    private static ClientPacket? EncodePickUp(in RobotCommand command, IRobotPerception perception)
    {
        if (!IsCoordinate(perception.Self.X) || !IsCoordinate(perception.Self.Y))
        {
            return null;
        }

        if (command.TargetId != 0 &&
            (!TryFindItem(perception.VisibleGroundItems.Span, command.TargetId, out RobotVisibleItem item) ||
             !item.CanPickUp))
        {
            return null;
        }

        return Grobal2.MakeDefaultMsg(
            Grobal2.CM_PICKUP,
            0,
            perception.Self.X,
            perception.Self.Y,
            0);
    }

    private static ClientPacket? EncodeItem(
        in RobotCommand command,
        IRobotPerception perception,
        bool requireTownReturn)
    {
        if (command.ItemSlot < 0 ||
            !TryFindInventoryItem(
                perception.InventoryItems.Span,
                command.ItemSlot,
                out RobotInventoryItemSummary item) ||
            item.RuntimeId <= 0 ||
            item.Count <= 0 ||
            requireTownReturn && (item.Capabilities & RobotItemCapabilities.TownReturn) == 0)
        {
            return null;
        }

        return Grobal2.MakeDefaultMsg(Grobal2.CM_EAT, item.RuntimeId, 0, 0, 0);
    }

    private static ClientPacket? EncodeInteract(in RobotCommand command, IRobotPerception perception)
    {
        if (command.TargetId <= 0 ||
            !TryFindActor(perception.VisibleActors.Span, command.TargetId, out RobotVisibleActor target) ||
            !target.IsAlive)
        {
            return null;
        }

        return Grobal2.MakeDefaultMsg(Grobal2.CM_CLICKNPC, command.TargetId, 0, 0, 0);
    }

    private static bool TryFindActor(
        ReadOnlySpan<RobotVisibleActor> actors,
        int targetId,
        out RobotVisibleActor target)
    {
        foreach (RobotVisibleActor actor in actors)
        {
            if (actor.Id == targetId)
            {
                target = actor;
                return true;
            }
        }

        target = default;
        return false;
    }

    private static bool TryFindItem(
        ReadOnlySpan<RobotVisibleItem> items,
        int targetId,
        out RobotVisibleItem target)
    {
        foreach (RobotVisibleItem item in items)
        {
            if (item.Id == targetId)
            {
                target = item;
                return true;
            }
        }

        target = default;
        return false;
    }

    private static bool TryFindInventoryItem(
        ReadOnlySpan<RobotInventoryItemSummary> items,
        int slot,
        out RobotInventoryItemSummary target)
    {
        foreach (RobotInventoryItemSummary item in items)
        {
            if (item.Slot == slot)
            {
                target = item;
                return true;
            }
        }

        target = default;
        return false;
    }

    private static int GetDirection(int sourceX, int sourceY, int targetX, int targetY)
    {
        int x = Math.Sign(targetX - sourceX);
        int y = Math.Sign(targetY - sourceY);
        return (x, y) switch
        {
            (0, -1) => 0,
            (1, -1) => 1,
            (1, 0) => 2,
            (1, 1) => 3,
            (0, 1) => 4,
            (-1, 1) => 5,
            (-1, 0) => 6,
            (-1, -1) => 7,
            _ => 0
        };
    }

    private static bool IsCoordinate(int value) => value is >= 0 and <= ushort.MaxValue;

    private static int LowWord(int value) => value & ushort.MaxValue;

    private static int HighWord(int value) => (int)((uint)value >> 16);
}
