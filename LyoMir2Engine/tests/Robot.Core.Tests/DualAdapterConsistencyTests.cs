using System.Runtime.InteropServices;
using System.Text.Json;
using Robot.Core;
using Robot.GameSvrAdapter;
using Robot.ProtocolAdapter;

namespace Robot.Core.Tests;

public sealed class DualAdapterConsistencyTests
{
    [Fact]
    public void StandardScenarioProducesIdenticalHighLevelDecisionsAcrossAdapters()
    {
        StandardScenarioBaseline baseline = LoadStandardScenarioBaseline();
        ScenarioFrame[] frames = BuildCompleteScenario().ToArray();
        string[] expectedDecisionKinds = frames
            .Select(frame => frame.ExpectedDecisionKind.ToString())
            .ToArray();
        string[] coveredDecisionKinds = frames
            .Select(frame => frame.ExpectedDecisionKind)
            .Distinct()
            .OrderBy(kind => (int)kind)
            .Select(kind => kind.ToString())
            .ToArray();

        Assert.Equal(1, baseline.SchemaVersion);
        Assert.Equal("robot-standard-multiframe-v1", baseline.ScenarioId);
        Assert.Equal(frames.Length, baseline.FrameCount);
        Assert.Equal(baseline.ExpectedDecisionKinds, expectedDecisionKinds);
        Assert.Equal(baseline.CoveredDecisionKinds, coveredDecisionKinds);
        Assert.Equal(Enum.GetNames<RobotDecisionKind>(), coveredDecisionKinds);
        Assert.NotEmpty(baseline.Seeds);

        foreach (uint seed in baseline.Seeds)
        {
            var config = new RobotBehaviorConfig
            {
                HealthItemThresholdPercent = 35,
                HealthItemCooldownTicks = 3,
                AttackRange = 1,
                PickUpRange = 1,
                SearchRange = 20,
                WanderIntervalTicks = 2,
                WanderRadius = 3
            };
            var configuration = new RobotConfiguration(new RobotIdentity(7), seed, config);
            var gameRuntime = new RobotRuntime(configuration);
            var protocolRuntime = new RobotRuntime(configuration);
            gameRuntime.Start();
            protocolRuntime.Start();
            var gameAdapter = new GameSvrRobotDecisionAdapter(gameRuntime);
            var protocolAdapter = new ProtocolRobotDecisionAdapter(protocolRuntime);
            var actualDecisionKinds = new List<string>(frames.Length);

            foreach (ScenarioFrame frame in frames)
            {
                GameSvrRobotPerceptionSnapshot gamePerception = frame.CreateGamePerception();
                RobotPerceptionSnapshot protocolPerception = frame.CreateProtocolPerception();

                AssertEquivalentPerception(gamePerception, protocolPerception);
                AssertIndependentBackingMemory(gamePerception, protocolPerception);

                GameSvrRobotDecisionResult gameResult = gameAdapter.Decide(gamePerception);
                ProtocolRobotDecisionResult protocolResult = protocolAdapter.Decide(protocolPerception);
                actualDecisionKinds.Add(gameResult.Core.Decision.Kind.ToString());

                Assert.Equal(frame.ExpectedDecisionKind, gameResult.Core.Decision.Kind);
                Assert.Equal(gameResult.Core, protocolResult.Core);
                Assert.Equal(gameResult.Command, protocolResult.Command);
                Assert.Equal(gameResult.HasCommand, protocolResult.HasCommand);
                Assert.Equal(gameAdapter.State, protocolAdapter.State);
                Assert.Equal(gameAdapter.Blackboard, protocolAdapter.Blackboard);
                Assert.Equal(gameRuntime.CaptureSnapshot(), protocolRuntime.CaptureSnapshot());
            }

            Assert.Equal(baseline.ExpectedDecisionKinds, actualDecisionKinds);
        }
    }

    [Fact]
    public void InProcessRobotAndProtocolRobotShareIdenticalLegacyDecisionStream()
    {
        var config = new RobotBehaviorConfig
        {
            HealthItemThresholdPercent = 35,
            HealthItemCooldownTicks = 3,
            AttackRange = 1,
            PickUpRange = 1,
            SearchRange = 20,
            WanderIntervalTicks = 2,
            WanderRadius = 3
        };
        var configuration = new RobotConfiguration(new RobotIdentity(8), 20260712, config);
        var inProcessRuntime = new RobotRuntime(configuration);
        var protocolRuntime = new RobotRuntime(configuration);
        inProcessRuntime.Start();
        protocolRuntime.Start();
        var inProcessRobot = new GameSvrRobotDecisionAdapter(inProcessRuntime);
        var protocolRobot = new ProtocolRobotDecisionAdapter(protocolRuntime);

        foreach (RobotObservation observation in BuildRecordedObservations())
        {
            GameSvrRobotCommand gameCommand = inProcessRobot.Decide(observation);
            ProtocolRobotCommand protocolCommand = protocolRobot.Decide(observation);

            AssertEquivalent(gameCommand, protocolCommand);
            Assert.Equal(inProcessRobot.Blackboard, protocolRobot.Blackboard);
        }
    }

    [Fact]
    public void AdaptersContainNoIndependentBehaviorConfiguration()
    {
        var gameFields = typeof(GameSvrRobotDecisionAdapter).GetFields(
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);
        var protocolFields = typeof(ProtocolRobotDecisionAdapter).GetFields(
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);

        Assert.DoesNotContain(gameFields, field => field.FieldType == typeof(RobotBehaviorConfig));
        Assert.DoesNotContain(protocolFields, field => field.FieldType == typeof(RobotBehaviorConfig));
        Assert.Single(gameFields, field => field.FieldType == typeof(RobotRuntime));
        Assert.Single(protocolFields, field => field.FieldType == typeof(RobotRuntime));
    }

    private static StandardScenarioBaseline LoadStandardScenarioBaseline()
    {
        string repositoryRoot = FindRepositoryRoot();
        string baselinePath = Path.Combine(
            repositoryRoot,
            "docs", "Architecture",
            "Acceptance",
            "robot-adapter-standard-scenario.json");
        string json = File.ReadAllText(baselinePath);
        return JsonSerializer.Deserialize<StandardScenarioBaseline>(
                   json,
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidDataException($"无法解析标准场景基线：{baselinePath}");
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("无法定位包含 LyoMir2.sln 的仓库根目录。");
    }

    private static IEnumerable<ScenarioFrame> BuildCompleteScenario()
    {
        yield return Frame(10, health: 30, canMove: true, canAttack: true,
            RobotDecisionKind.UseHealthItem,
            actors: [new RobotVisibleActor(101, 13, 10, true, true)]);
        yield return Frame(11, health: 30, canMove: true, canAttack: true,
            RobotDecisionKind.MoveToActor,
            actors: [new RobotVisibleActor(101, 13, 10, true, true)]);
        yield return Frame(12, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.Attack,
            actors: [new RobotVisibleActor(101, 11, 10, true, true)]);
        yield return Frame(13, health: 30, canMove: true, canAttack: true,
            RobotDecisionKind.UseHealthItem,
            actors: [new RobotVisibleActor(101, 11, 10, true, true)]);
        yield return Frame(14, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.MoveToItem,
            items: [new RobotVisibleItem(501, 13, 10, true)]);
        yield return Frame(15, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.PickUp,
            items: [new RobotVisibleItem(501, 10, 11, true)]);
        yield return Frame(16, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.Wander);
        yield return Frame(17, health: 80, canMove: false, canAttack: false,
            RobotDecisionKind.None);
        yield return Frame(18, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.Attack,
            actors:
            [
                new RobotVisibleActor(300, 11, 10, true, true),
                new RobotVisibleActor(200, 9, 10, true, true)
            ]);
        yield return Frame(19, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.Attack,
            actors:
            [
                new RobotVisibleActor(100, 11, 10, true, true),
                new RobotVisibleActor(200, 9, 10, true, true)
            ]);
        yield return Frame(20, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.MoveToActor,
            actors: [new RobotVisibleActor(400, 14, 10, true, true)]);
        yield return Frame(21, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.MoveToPosition,
            directive: new RobotDirective(RobotDirectiveKind.MoveToPosition, X: 18, Y: 16, StopRange: 2));
        yield return Frame(22, health: 80, canMove: true, canAttack: true,
            RobotDecisionKind.ReturnToTown,
            directive: new RobotDirective(RobotDirectiveKind.ReturnToTown));
    }

    private static ScenarioFrame Frame(
        long tick,
        int health,
        bool canMove,
        bool canAttack,
        RobotDecisionKind expectedDecisionKind,
        RobotVisibleActor[]? actors = null,
        RobotVisibleItem[]? items = null,
        RobotDirective directive = default)
    {
        return new ScenarioFrame(
            tick,
            new RobotSelfState(10, 10, health, 100, 2, 4, canMove, canAttack),
            new RobotMapSummary(
                MapId: 3,
                InstanceId: 27,
                Width: 512,
                Height: 512,
                RobotMapCapabilities.AllowsCombat |
                RobotMapCapabilities.AllowsItemUse |
                RobotMapCapabilities.AllowsTownReturn),
            actors ?? [],
            items ?? [],
            [
                new RobotSkillSummary(
                    SkillId: 11,
                    Level: 3,
                    Range: 5,
                    ManaCost: 8,
                    ReadyAtTick: tick + 1,
                    RobotSkillCapabilities.Attack | RobotSkillCapabilities.Area)
            ],
            [
                new RobotInventoryItemSummary(
                    RuntimeId: 9001,
                    TemplateId: 120,
                    Slot: 4,
                    Count: 2,
                    RobotItemCapabilities.Usable | RobotItemCapabilities.Consumable),
                new RobotInventoryItemSummary(
                    RuntimeId: 9002,
                    TemplateId: 220,
                    Slot: 8,
                    Count: 1,
                    RobotItemCapabilities.Quest)
            ],
            [
                new RobotTaskSummary(
                    TaskId: 77,
                    RobotTaskState.Active,
                    Progress: checked((int)(tick - 10)),
                    Goal: 10,
                    TargetEntityId: 400)
            ],
            directive,
            expectedDecisionKind);
    }

    private static IEnumerable<RobotObservation> BuildRecordedObservations()
    {
        yield return Observe(10, health: 30, healthItems: 2, itemSlot: 4,
            actors: [new RobotVisibleActor(101, 12, 10, true, true)]);
        yield return Observe(11, health: 32, healthItems: 1, itemSlot: 4,
            actors: [new RobotVisibleActor(101, 11, 10, true, true)]);
        yield return Observe(12, health: 80, healthItems: 1, itemSlot: 4,
            actors: [new RobotVisibleActor(101, 11, 10, true, true)]);
        yield return Observe(13, health: 80, healthItems: 1, itemSlot: 4,
            items: [new RobotVisibleItem(501, 10, 11, true)]);
        yield return Observe(14, health: 80, healthItems: 1, itemSlot: 4);
        yield return Observe(15, health: 80, healthItems: 1, itemSlot: 4);
        yield return Observe(16, health: 80, healthItems: 1, itemSlot: 4);
    }

    private static RobotObservation Observe(
        long tick,
        int health,
        int healthItems,
        int itemSlot,
        RobotVisibleActor[]? actors = null,
        RobotVisibleItem[]? items = null) =>
        new(
            tick,
            new RobotSelfState(10, 10, health, 100, healthItems, itemSlot, true, true),
            actors ?? [],
            items ?? []);

    private static void AssertEquivalentPerception(
        in GameSvrRobotPerceptionSnapshot game,
        in RobotPerceptionSnapshot protocol)
    {
        Assert.Equal(game.Tick, protocol.Tick);
        Assert.Equal(game.Self, protocol.Self);
        Assert.Equal(game.Map, protocol.Map);
        Assert.Equal(game.VisibleActors.ToArray(), protocol.VisibleActors.ToArray());
        Assert.Equal(game.VisibleGroundItems.ToArray(), protocol.VisibleGroundItems.ToArray());
        Assert.Equal(game.Skills.ToArray(), protocol.Skills.ToArray());
        Assert.Equal(game.Directive, protocol.Directive);
        Assert.Equal(game.InventoryItems.ToArray(), protocol.InventoryItems.ToArray());
        Assert.Equal(game.Tasks.ToArray(), protocol.Tasks.ToArray());
    }

    private static void AssertIndependentBackingMemory(
        in GameSvrRobotPerceptionSnapshot game,
        in RobotPerceptionSnapshot protocol)
    {
        AssertIndependent(game.VisibleActors, protocol.VisibleActors);
        AssertIndependent(game.VisibleGroundItems, protocol.VisibleGroundItems);
        AssertIndependent(game.Skills, protocol.Skills);
        AssertIndependent(game.InventoryItems, protocol.InventoryItems);
        AssertIndependent(game.Tasks, protocol.Tasks);
    }

    private static void AssertIndependent<T>(ReadOnlyMemory<T> left, ReadOnlyMemory<T> right)
    {
        if (left.IsEmpty || right.IsEmpty)
        {
            return;
        }

        Assert.True(MemoryMarshal.TryGetArray(left, out ArraySegment<T> leftSegment));
        Assert.True(MemoryMarshal.TryGetArray(right, out ArraySegment<T> rightSegment));
        Assert.NotSame(leftSegment.Array, rightSegment.Array);
    }

    private static void AssertEquivalent(
        in GameSvrRobotCommand gameCommand,
        in ProtocolRobotCommand protocolCommand)
    {
        Assert.Equal(gameCommand.Kind, protocolCommand.Kind);
        Assert.Equal(gameCommand.TargetRuntimeId, protocolCommand.TargetObjectId);
        Assert.Equal(gameCommand.X, protocolCommand.DestinationX);
        Assert.Equal(gameCommand.Y, protocolCommand.DestinationY);
        Assert.Equal(gameCommand.BagSlot, protocolCommand.InventorySlot);
    }

    private sealed record StandardScenarioBaseline(
        int SchemaVersion,
        string ScenarioId,
        int FrameCount,
        uint[] Seeds,
        string[] ExpectedDecisionKinds,
        string[] CoveredDecisionKinds);

    private sealed record ScenarioFrame(
        long Tick,
        RobotSelfState Self,
        RobotMapSummary Map,
        RobotVisibleActor[] VisibleActors,
        RobotVisibleItem[] VisibleGroundItems,
        RobotSkillSummary[] Skills,
        RobotInventoryItemSummary[] InventoryItems,
        RobotTaskSummary[] Tasks,
        RobotDirective Directive,
        RobotDecisionKind ExpectedDecisionKind)
    {
        public GameSvrRobotPerceptionSnapshot CreateGamePerception()
        {
            return new GameSvrRobotPerceptionSnapshot(
                Tick,
                Self,
                Map,
                VisibleActors.ToArray(),
                VisibleGroundItems.ToArray(),
                Skills.ToArray(),
                InventoryItems.ToArray(),
                Tasks.ToArray(),
                Directive);
        }

        public RobotPerceptionSnapshot CreateProtocolPerception()
        {
            return new RobotPerceptionSnapshot(
                Tick,
                Self,
                Map,
                VisibleActors.ToArray(),
                VisibleGroundItems.ToArray(),
                Skills.ToArray(),
                InventoryItems.ToArray(),
                Tasks.ToArray(),
                Directive);
        }
    }
}
