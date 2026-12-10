using Robot.Core;
using Robot.ProtocolAdapter;
using RobotSvr.Host;
using SystemModule;

namespace Robot.Core.Tests;

public sealed class ProtocolRobotPerceptionStateTests
{
    [Fact]
    public void CaptureExposesOnlyUnknownMapAndBoundedLocalPerception()
    {
        var state = new ProtocolRobotPerceptionState(selfObjectId: 42, x: 10, y: 20);

        RobotPerceptionSnapshot snapshot = state.CaptureNext();

        Assert.Equal(1, snapshot.Tick);
        Assert.Equal(10, snapshot.Self.X);
        Assert.Equal(20, snapshot.Self.Y);
        Assert.Equal(-1, snapshot.Map.MapId);
        Assert.Equal(-1, snapshot.Map.InstanceId);
        Assert.Equal(0, snapshot.Map.Width);
        Assert.Equal(0, snapshot.Map.Height);
        Assert.Equal(RobotMapCapabilities.None, snapshot.Map.Capabilities);
        Assert.True(snapshot.VisibleActors.IsEmpty);
        Assert.True(snapshot.VisibleGroundItems.IsEmpty);
        Assert.True(snapshot.Skills.IsEmpty);
        Assert.True(snapshot.InventoryItems.IsEmpty);
        Assert.True(snapshot.Tasks.IsEmpty);
    }

    [Fact]
    public void OnlyServerConfirmedSelfMovementMutatesLocalState()
    {
        var state = new ProtocolRobotPerceptionState(selfObjectId: 42, x: 10, y: 20);
        state.ApplyServerMessage(Message(recog: 99, Grobal2.SM_WALK, x: 30, y: 40));
        state.ApplyServerMessage(Message(recog: 42, ident: ushort.MaxValue, x: 50, y: 60));

        RobotPerceptionSnapshot unchanged = state.CaptureNext();

        Assert.Equal(10, unchanged.Self.X);
        Assert.Equal(20, unchanged.Self.Y);

        state.ApplyServerMessage(Message(recog: 42, Grobal2.SM_WALK, x: 31, y: 41));
        RobotPerceptionSnapshot confirmed = state.CaptureNext();

        Assert.Equal(31, confirmed.Self.X);
        Assert.Equal(41, confirmed.Self.Y);
        Assert.True(confirmed.VisibleActors.IsEmpty);
        Assert.True(confirmed.VisibleGroundItems.IsEmpty);
    }

    [Fact]
    public void SubmittedCommandsCanOnlyPredictOwnMovement()
    {
        var state = new ProtocolRobotPerceptionState(selfObjectId: 42, x: 10, y: 20);
        RobotCommand attack = RobotCommand.Attack(tick: 1, sequence: 1, targetId: 900);
        var hit = new ProtocolWireMessage(Grobal2.CM_HIT, 0, 0, 0, 0, string.Empty);

        state.ApplySubmittedPrediction(attack, hit);
        RobotPerceptionSnapshot afterAttack = state.CaptureNext();

        Assert.Equal(10, afterAttack.Self.X);
        Assert.Equal(20, afterAttack.Self.Y);
        Assert.True(afterAttack.VisibleActors.IsEmpty);

        RobotCommand move = RobotCommand.Move(tick: 2, sequence: 2, x: 12, y: 22);
        var walk = new ProtocolWireMessage(
            Grobal2.CM_WALK,
            HUtil32.MakeLong(12, 22),
            0,
            0,
            0,
            string.Empty);
        state.ApplySubmittedPrediction(move, walk);
        RobotPerceptionSnapshot predicted = state.CaptureNext();

        Assert.Equal(12, predicted.Self.X);
        Assert.Equal(22, predicted.Self.Y);
        Assert.True(predicted.VisibleActors.IsEmpty);
        Assert.True(predicted.VisibleGroundItems.IsEmpty);
    }

    [Fact]
    public void RobotSvrAssemblyContainsNoWorldAuthorityTypes()
    {
        string[] forbiddenTypeSegments =
        [
            "Monster",
            "Drop",
            "Loot",
            "Damage",
            "CombatResolver",
            "MapGrid",
            "PathFinder"
        ];
        Type[] robotSvrTypes = typeof(ProtocolRobotSession).Assembly.GetTypes()
            .Where(static type =>
                type.Namespace?.StartsWith("RobotSvr", StringComparison.Ordinal) == true)
            .ToArray();

        Assert.DoesNotContain(
            robotSvrTypes,
            type => forbiddenTypeSegments.Any(segment =>
                type.Name.Contains(segment, StringComparison.OrdinalIgnoreCase)));
    }
    private static ProtocolGatewayMessage Message(int recog, int ident, int x, int y)
    {
        return new ProtocolGatewayMessage(
            new ClientPacket
            {
                Recog = recog,
                Ident = checked((ushort)ident),
                Param = checked((ushort)x),
                Tag = checked((ushort)y)
            },
            string.Empty);
    }
}
