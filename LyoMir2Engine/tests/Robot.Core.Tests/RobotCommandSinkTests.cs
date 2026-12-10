using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotCommandSinkTests
{
    [Fact]
    public void CommandContractCoversEveryRequiredIntent()
    {
        RobotCommand[] commands =
        {
            RobotCommand.Move(10, 1, 20, 21, 100),
            RobotCommand.Attack(10, 2, 101),
            RobotCommand.CastSkill(10, 3, 200, 102, 22, 23),
            RobotCommand.PickUp(10, 4, 300, 24, 25),
            RobotCommand.UseItem(10, 5, 6, 103),
            RobotCommand.Interact(10, 6, 104),
            RobotCommand.ReturnToTown(10, 7, 8)
        };

        Assert.Equal(Enum.GetValues<RobotCommandKind>(), commands.Select(command => command.Kind));
        Assert.Equal(100, commands[0].TargetId);
        Assert.Equal(200, commands[2].SkillId);
        Assert.Equal(6, commands[4].ItemSlot);
        Assert.Equal(8, commands[6].ItemSlot);
    }

    [Theory]
    [InlineData(RobotDecisionKind.UseHealthItem, RobotCommandKind.UseItem)]
    [InlineData(RobotDecisionKind.Attack, RobotCommandKind.Attack)]
    [InlineData(RobotDecisionKind.MoveToActor, RobotCommandKind.Move)]
    [InlineData(RobotDecisionKind.PickUp, RobotCommandKind.PickUp)]
    [InlineData(RobotDecisionKind.MoveToItem, RobotCommandKind.Move)]
    [InlineData(RobotDecisionKind.Wander, RobotCommandKind.Move)]
    public void ExistingDecisionsMapToUnifiedCommands(RobotDecisionKind decisionKind, RobotCommandKind commandKind)
    {
        var decision = new RobotDecision(decisionKind, TargetId: 7, X: 8, Y: 9, ItemSlot: 10);

        bool mapped = RobotDecisionCommandMapper.TryMap(decision, 100, 200, out RobotCommand command);

        Assert.True(mapped);
        Assert.Equal(commandKind, command.Kind);
        Assert.Equal(100, command.Tick);
        Assert.Equal(200, command.Sequence);
    }

    [Fact]
    public void NoneDecisionDoesNotReachSink()
    {
        var sink = new RecordingSink(accept: true);

        bool accepted = sink.TrySubmit(RobotDecision.None, tick: 10, sequence: 1);

        Assert.True(accepted);
        Assert.Empty(sink.Commands);
    }

    [Fact]
    public void UnknownDecisionDoesNotReachSink()
    {
        var sink = new RecordingSink(accept: true);
        var decision = new RobotDecision((RobotDecisionKind)int.MaxValue);

        bool accepted = sink.TrySubmit(decision, tick: 10, sequence: 1);

        Assert.True(accepted);
        Assert.Empty(sink.Commands);
    }

    [Fact]
    public void SinkBackpressureIsReturnedToCaller()
    {
        var sink = new RecordingSink(accept: false);
        var decision = new RobotDecision(RobotDecisionKind.Attack, TargetId: 7);

        bool accepted = sink.TrySubmit(decision, tick: 10, sequence: 2);

        Assert.False(accepted);
        Assert.Single(sink.Commands);
        Assert.Equal(RobotCommandKind.Attack, sink.Commands[0].Kind);
    }

    [Fact]
    public void UnifiedCommandIsAHostIndependentValueContract()
    {
        Type commandType = typeof(RobotCommand);
        Assert.True(commandType.IsValueType);
        foreach (System.Reflection.PropertyInfo property in commandType.GetProperties())
        {
            string assemblyName = property.PropertyType.Assembly.GetName().Name ?? string.Empty;
            Assert.False(assemblyName.StartsWith("GameSvr", StringComparison.Ordinal));
            Assert.False(assemblyName.StartsWith("RobotSvr", StringComparison.Ordinal));
        }
    }

    private sealed class RecordingSink(bool accept) : IRobotCommandSink
    {
        public List<RobotCommand> Commands { get; } = [];

        public bool TrySubmit(in RobotCommand command)
        {
            Commands.Add(command);
            return accept;
        }
    }
}
