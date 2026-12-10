using Robot.Core;
using Robot.GameSvrAdapter;
using Robot.ProtocolAdapter;

namespace Robot.Core.Tests;

public sealed class RobotAdapterSemanticContractTests
{
    [Fact]
    public void EveryRequiredIntentHasOneSharedWellFormedShape()
    {
        RobotCommand[] commands =
        {
            RobotCommand.Move(10, 1, 20, 21, 100),
            RobotCommand.Attack(10, 2, 101),
            RobotCommand.CastSkill(10, 3, 200, 102, 22, 23),
            RobotCommand.PickUp(10, 4, 300, 24, 25),
            RobotCommand.UseItem(10, 5, 6, 103),
            RobotCommand.Interact(10, 6, 104),
            RobotCommand.ReturnToTown(10, 7),
            RobotCommand.ReturnToTown(10, 8, 8)
        };

        Assert.All(commands, static command =>
            Assert.True(RobotCommandSemantics.IsWellFormed(command), command.ToString()));

        var queue = new RecordingQueue();
        var sink = new GameSvrRobotCommandSink(new RobotIdentity(1), queue);
        Assert.All(commands, command => Assert.True(sink.TrySubmit(command)));
        Assert.Equal(commands, queue.Commands);
    }

    [Fact]
    public void BothTransportBoundariesRejectMalformedHighLevelShapesBeforeSideEffects()
    {
        RobotCommand[] malformed =
        {
            RobotCommand.Move(-1, 1, 1, 1),
            RobotCommand.Attack(1, 0, 1),
            new(RobotCommandKind.Move, 1, 1, X: 1, Y: 1, SkillId: 9),
            RobotCommand.Attack(1, 1, 0),
            RobotCommand.CastSkill(1, 1, 0, 1, 1, 1),
            RobotCommand.PickUp(1, 1, -1, 1, 1),
            RobotCommand.UseItem(1, 1, -1),
            RobotCommand.Interact(1, 1, 0),
            new(RobotCommandKind.ReturnToTown, 1, 1, TargetId: 5, ItemSlot: -1),
            new((RobotCommandKind)int.MaxValue, 1, 1)
        };
        var queue = new RecordingQueue();
        var sink = new GameSvrRobotCommandSink(new RobotIdentity(1), queue);
        var encoder = new ProtocolRobotCommandEncoder();
        RobotPerceptionSnapshot perception = EmptyPerception();

        foreach (RobotCommand command in malformed)
        {
            Assert.False(RobotCommandSemantics.IsWellFormed(command));
            Assert.False(sink.TrySubmit(command));
            Assert.False(encoder.TryEncode(command, perception, out _));
        }

        Assert.Empty(queue.Commands);
    }

    [Fact]
    public void AdapterResultsAreViewsOverTheSameCoreDecisionResult()
    {
        Assert.Equal(
            typeof(RobotCoreDecisionResult),
            typeof(GameSvrRobotDecisionResult).GetProperty(nameof(GameSvrRobotDecisionResult.Core))!.PropertyType);
        Assert.Equal(
            typeof(RobotCoreDecisionResult),
            typeof(ProtocolRobotDecisionResult).GetProperty(nameof(ProtocolRobotDecisionResult.Core))!.PropertyType);

        GameSvrRobotDecisionResult game = DecideGame();
        ProtocolRobotDecisionResult protocol = DecideProtocol();
        Assert.Equal(game.Core, protocol.Core);
        Assert.Equal(game.Core.Command, game.Command);
        Assert.Equal(protocol.Core.Command, protocol.Command);
    }

    private static GameSvrRobotDecisionResult DecideGame()
    {
        return new GameSvrRobotDecisionAdapter(CreateRuntime()).Decide(EmptyPerception());
    }

    private static ProtocolRobotDecisionResult DecideProtocol()
    {
        return new ProtocolRobotDecisionAdapter(CreateRuntime()).Decide(EmptyPerception());
    }

    private static RobotRuntime CreateRuntime()
    {
        var runtime = new RobotRuntime(new RobotConfiguration(
            new RobotIdentity(1),
            123,
            new RobotBehaviorConfig
            {
                EnableItemPickup = false,
                EnableWander = false,
                HealthItemThresholdPercent = 0
            }));
        runtime.Start();
        return runtime;
    }

    private static RobotPerceptionSnapshot EmptyPerception()
    {
        return new RobotPerceptionSnapshot(
            1,
            new RobotSelfState(10, 10, 100, 100, 0, -1, true, true),
            default,
            Array.Empty<RobotVisibleActor>(),
            Array.Empty<RobotVisibleItem>(),
            Array.Empty<RobotSkillSummary>(),
            Array.Empty<RobotInventoryItemSummary>(),
            Array.Empty<RobotTaskSummary>());
    }

    private sealed class RecordingQueue : IGameSvrRobotInputQueue
    {
        public List<RobotCommand> Commands { get; } = [];

        public bool TryEnqueue(RobotIdentity identity, in RobotCommand command)
        {
            Commands.Add(command);
            return true;
        }
    }
}
