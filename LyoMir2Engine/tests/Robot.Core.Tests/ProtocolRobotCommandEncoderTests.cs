using Robot.Core;
using Robot.ProtocolAdapter;
using SystemModule;

namespace Robot.Core.Tests;

public sealed class ProtocolRobotCommandEncoderTests
{
    private readonly ProtocolRobotCommandEncoder _encoder = new();
    private readonly RobotPerceptionSnapshot _perception = CreatePerception();

    [Fact]
    public void MoveUsesOneRealWalkStepTowardHighLevelDestination()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.Move(1, 1, 15, 5),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_WALK, packet.Ident);
        Assert.Equal(HUtil32.MakeLong(11, 9), packet.Recog);
        Assert.Equal(1, packet.Tag);
    }

    [Fact]
    public void AttackUsesSelfPositionAndDirectionToVisibleTarget()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.Attack(1, 1, 99),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_HIT, packet.Ident);
        Assert.Equal(HUtil32.MakeLong(10, 10), packet.Recog);
        Assert.Equal(1, packet.Tag);
    }

    [Fact]
    public void SkillCarriesCoordinatesSkillAndSplitTargetId()
    {
        const int targetId = 0x0001_0063;
        RobotPerceptionSnapshot perception = _perception with
        {
            VisibleActors = new RobotVisibleActor[]
            {
                new(targetId, 11, 9, true, true),
                new(100, 12, 10, true, false)
            }
        };

        Assert.True(_encoder.TryEncode(
            RobotCommand.CastSkill(1, 1, 7, targetId, 0, 0),
            perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_SPELL, packet.Ident);
        Assert.Equal(HUtil32.MakeLong(11, 9), packet.Recog);
        Assert.Equal(0x0063, packet.Param);
        Assert.Equal(7, packet.Tag);
        Assert.Equal(1, packet.Series);
    }

    [Fact]
    public void PickUpUsesCurrentPositionAndRejectsUnknownGroundItem()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.PickUp(1, 1, 200, 10, 10),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_PICKUP, packet.Ident);
        Assert.Equal(10, packet.Param);
        Assert.Equal(10, packet.Tag);
        Assert.False(_encoder.TryEncode(
            RobotCommand.PickUp(1, 2, 404, 10, 10),
            _perception,
            out _));
    }

    [Fact]
    public void UseItemMapsInventorySlotToServerRuntimeId()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.UseItem(1, 1, 3),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_EAT, packet.Ident);
        Assert.Equal(500, packet.Recog);
        Assert.False(_encoder.TryEncode(
            RobotCommand.UseItem(1, 2, 30),
            _perception,
            out _));
    }

    [Fact]
    public void InteractUsesVisibleNpcRuntimeId()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.Interact(1, 1, 100),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_CLICKNPC, packet.Ident);
        Assert.Equal(100, packet.Recog);
    }

    [Fact]
    public void ReturnToTownRequiresTownReturnItemAndUsesEatProtocol()
    {
        Assert.True(_encoder.TryEncode(
            RobotCommand.ReturnToTown(1, 1, 4),
            _perception,
            out ProtocolWireMessage message));

        ClientPacket packet = Decode(message);
        Assert.Equal(Grobal2.CM_EAT, packet.Ident);
        Assert.Equal(600, packet.Recog);
        Assert.False(_encoder.TryEncode(
            RobotCommand.ReturnToTown(1, 2, 3),
            _perception,
            out _));
    }

    private static ClientPacket Decode(in ProtocolWireMessage message)
    {
        Assert.Equal(Grobal2.DEFBLOCKSIZE, message.Payload.Length);
        return EDcode.DecodePacket(message.Payload);
    }

    private static RobotPerceptionSnapshot CreatePerception()
    {
        return new RobotPerceptionSnapshot(
            1,
            new RobotSelfState(10, 10, 100, 100, 1, 3, true, true),
            new RobotMapSummary(
                1,
                0,
                100,
                100,
                RobotMapCapabilities.AllowsCombat |
                RobotMapCapabilities.AllowsItemUse |
                RobotMapCapabilities.AllowsTownReturn),
            new RobotVisibleActor[]
            {
                new(99, 11, 9, true, true),
                new(100, 12, 10, true, false)
            },
            new RobotVisibleItem[] { new(200, 10, 10, true) },
            ReadOnlyMemory<RobotSkillSummary>.Empty,
            new RobotInventoryItemSummary[]
            {
                new(500, 50, 3, 2, RobotItemCapabilities.Usable | RobotItemCapabilities.Consumable),
                new(600, 60, 4, 1, RobotItemCapabilities.Usable | RobotItemCapabilities.TownReturn)
            },
            ReadOnlyMemory<RobotTaskSummary>.Empty);
    }
}
