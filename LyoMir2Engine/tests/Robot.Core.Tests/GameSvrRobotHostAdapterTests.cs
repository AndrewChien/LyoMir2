using Robot.Core;
using Robot.GameSvrAdapter;

namespace Robot.Core.Tests;

public sealed class GameSvrRobotHostAdapterTests
{
    [Theory]
    [InlineData(null, RobotHostMode.InProcess, false, true)]
    [InlineData("", RobotHostMode.InProcess, false, true)]
    [InlineData("inprocess", RobotHostMode.InProcess, true, true)]
    [InlineData("GameSvr", RobotHostMode.InProcess, true, true)]
    [InlineData("protocol", RobotHostMode.Protocol, true, true)]
    [InlineData("RobotSvr", RobotHostMode.Protocol, true, true)]
    [InlineData("unexpected", RobotHostMode.InProcess, true, false)]
    public void HostingPolicyDefaultsSafelyAndRequiresExplicitProtocolOptIn(
        string? value,
        RobotHostMode expectedMode,
        bool expectedExplicit,
        bool expectedValid)
    {
        RobotHostSelection selection = RobotHostingPolicy.Resolve(value);

        Assert.Equal(expectedMode, selection.Mode);
        Assert.Equal(expectedExplicit, selection.IsExplicit);
        Assert.Equal(expectedValid, selection.IsValid);
        Assert.Equal(expectedMode == RobotHostMode.InProcess, selection.UsesInProcessAdapter);
        Assert.Equal(expectedMode == RobotHostMode.Protocol, selection.UsesProtocolAdapter);
    }

    [Fact]
    public void InProcessAdapterHasNoSocketOrClientWorldDependency()
    {
        string[] references = typeof(GameSvrRobotDecisionAdapter).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(references, name =>
            name.StartsWith("System.Net.Sockets", StringComparison.Ordinal));
        Assert.DoesNotContain(references, name =>
            name.StartsWith("RobotSvr", StringComparison.Ordinal));
        Assert.DoesNotContain(references, name =>
            name.StartsWith("Robot.ProtocolAdapter", StringComparison.Ordinal));
    }

    [Fact]
    public void PerceptionSnapshotExposesEveryHostProjection()
    {
        var snapshot = new GameSvrRobotPerceptionSnapshot(
            Tick: 42,
            new RobotSelfState(1, 2, 30, 40, 1, 3, true, true),
            new RobotMapSummary(5, 6, 100, 80, RobotMapCapabilities.AllowsCombat),
            new[] { new RobotVisibleActor(7, 8, 9, true, true) },
            new[] { new RobotVisibleItem(10, 11, 12, true) },
            new[] { new RobotSkillSummary(13, 2, 4, 5, 50, RobotSkillCapabilities.Attack) },
            new[] { new RobotInventoryItemSummary(14, 15, 3, 1, RobotItemCapabilities.Usable) },
            new[] { new RobotTaskSummary(16, RobotTaskState.Active, 1, 2, 7) });

        IRobotPerception perception = snapshot;

        Assert.Equal(42, perception.Tick);
        Assert.Equal(5, perception.Map.MapId);
        Assert.Single(perception.VisibleActors.ToArray());
        Assert.Single(perception.VisibleGroundItems.ToArray());
        Assert.Single(perception.Skills.ToArray());
        Assert.Single(perception.InventoryItems.ToArray());
        Assert.Single(perception.Tasks.ToArray());
    }

    [Fact]
    public void DecisionUsesPerceptionTickAndRuntimeDecisionSequence()
    {
        var runtime = CreateRuntime();
        var adapter = new GameSvrRobotDecisionAdapter(runtime);
        var perception = Perceive(
            tick: 123,
            actors: new[] { new RobotVisibleActor(77, 11, 10, true, true) });

        GameSvrRobotDecisionResult result = adapter.Decide(perception);

        Assert.True(result.HasCommand);
        Assert.Equal(RobotDecisionKind.Attack, result.Decision.Kind);
        Assert.Equal(RobotCommandKind.Attack, result.Command.Kind);
        Assert.Equal(123, result.Command.Tick);
        Assert.Equal(adapter.Blackboard.DecisionSequence, result.Command.Sequence);
        Assert.Equal(77, result.Command.TargetId);
    }

    [Fact]
    public void CommandSinkForwardsAllIntentFieldsAndBackpressure()
    {
        var queue = new RecordingQueue(accept: false);
        var sink = new GameSvrRobotCommandSink(new RobotIdentity(99), queue);
        RobotCommand[] commands =
        {
            RobotCommand.Move(1, 1, 2, 3, 4),
            RobotCommand.Attack(1, 2, 5),
            RobotCommand.CastSkill(1, 3, 6, 7, 8, 9),
            RobotCommand.PickUp(1, 4, 10, 11, 12),
            RobotCommand.UseItem(1, 5, 13, 14),
            RobotCommand.Interact(1, 6, 15),
            RobotCommand.ReturnToTown(1, 7, 16)
        };

        foreach (RobotCommand command in commands)
        {
            Assert.False(sink.TrySubmit(command));
        }

        Assert.Equal(commands, queue.Commands);
        Assert.All(queue.Identities, identity => Assert.Equal(new RobotIdentity(99), identity));
    }

    [Fact]
    public void DecideAndSubmitSkipsNoneAndPropagatesQueueBackpressure()
    {
        var idleAdapter = new GameSvrRobotDecisionAdapter(CreateRuntime());
        var idleQueue = new RecordingQueue(accept: false);
        var idleSink = new GameSvrRobotCommandSink(new RobotIdentity(7), idleQueue);

        GameSvrRobotDecisionResult idle = idleAdapter.DecideAndSubmit(
            Perceive(1, canAttack: false), idleSink, out bool idleSubmitted);

        Assert.False(idle.HasCommand);
        Assert.True(idleSubmitted);
        Assert.Empty(idleQueue.Commands);

        var attackAdapter = new GameSvrRobotDecisionAdapter(CreateRuntime());
        var attackQueue = new RecordingQueue(accept: false);
        var attackSink = new GameSvrRobotCommandSink(new RobotIdentity(7), attackQueue);
        GameSvrRobotDecisionResult attack = attackAdapter.DecideAndSubmit(
            Perceive(2, actors: new[] { new RobotVisibleActor(8, 11, 10, true, true) }),
            attackSink,
            out bool attackSubmitted);

        Assert.True(attack.HasCommand);
        Assert.False(attackSubmitted);
        Assert.Single(attackQueue.Commands);
    }

    private static RobotRuntime CreateRuntime()
    {
        var runtime = new RobotRuntime(new RobotConfiguration(
            new RobotIdentity(7),
            123,
            new RobotBehaviorConfig
            {
                EnableItemPickup = false,
                EnableWander = false,
                HealthItemThresholdPercent = 0,
                AttackRange = 1,
                SearchRange = 20
            }));
        runtime.Start();
        return runtime;
    }

    private static GameSvrRobotPerceptionSnapshot Perceive(
        long tick,
        bool canAttack = true,
        RobotVisibleActor[]? actors = null)
    {
        return new GameSvrRobotPerceptionSnapshot(
            tick,
            new RobotSelfState(10, 10, 100, 100, 0, -1, true, canAttack),
            default,
            actors ?? Array.Empty<RobotVisibleActor>(),
            ReadOnlyMemory<RobotVisibleItem>.Empty,
            ReadOnlyMemory<RobotSkillSummary>.Empty,
            ReadOnlyMemory<RobotInventoryItemSummary>.Empty,
            ReadOnlyMemory<RobotTaskSummary>.Empty);
    }

    private sealed class RecordingQueue(bool accept) : IGameSvrRobotInputQueue
    {
        public List<RobotIdentity> Identities { get; } = [];

        public List<RobotCommand> Commands { get; } = [];

        public bool TryEnqueue(RobotIdentity identity, in RobotCommand command)
        {
            Identities.Add(identity);
            Commands.Add(command);
            return accept;
        }
    }
}
