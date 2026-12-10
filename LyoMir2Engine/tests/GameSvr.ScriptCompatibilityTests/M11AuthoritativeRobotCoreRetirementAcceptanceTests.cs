using Robot.Core;
using Robot.GameSvrAdapter;
using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M11AuthoritativeRobotCoreRetirementAcceptanceTests
{
    private static readonly string[] RetiredProductionSymbols =
    [
        "RobotCoreRollout",
        "RobotCoreCompatibilityMetrics",
        "RunSharedRobotCoreCompatibilitySlice",
        "ProcessAiPlayObjectDataLegacy",
        "ProcessAIPlayObjectLegacyTick",
        "RobotWorldInputPipelineFeature",
        "RobotDecisionBudgetFeature",
        "ScheduleAIPlayObjectWorldInputsWithoutBudgets",
        "LYOMIR_ROBOT_CORE_MODE",
        "LYOMIR2_ROBOT_WORLD_INPUT_PIPELINE",
        "LYOMIR2_ROBOT_DECISION_BUDGETS"
    ];

    [Fact]
    public void ProductionSourcesContainNoRetiredRobotSymbols()
    {
        string root = FindRepositoryRoot();
        string[] sources = EnumerateProductionSources(root).ToArray();

        Assert.NotEmpty(sources);
        foreach (string path in sources)
        {
            string source = File.ReadAllText(path);
            foreach (string retired in RetiredProductionSymbols)
            {
                Assert.DoesNotContain(retired, source, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void RobotRunUsesOnlySharedHighLevelDecisionAndHostMaintenance()
    {
        string root = FindRepositoryRoot();
        string source = Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.Base.cs");
        string run = ExtractMethod(source, "public override void Run()");

        Assert.Contains("RunSharedRobotCoreDecision();", run, StringComparison.Ordinal);
        Assert.Contains("MaintainSharedRobotHostState(now);", run, StringComparison.Ordinal);
        Assert.DoesNotContain("SearchTarget(", run, StringComparison.Ordinal);
        Assert.DoesNotContain("Thinking(", run, StringComparison.Ordinal);
        Assert.DoesNotContain("AttackTarget(", run, StringComparison.Ordinal);
        Assert.DoesNotContain("AutoAvoid(", run, StringComparison.Ordinal);
        Assert.DoesNotContain("FollowMaster(", run, StringComparison.Ordinal);
        Assert.DoesNotContain("Wondering(", run, StringComparison.Ordinal);

        Assert.False(File.Exists(Path.Combine(root, "src", "GameSvr", "RobotPlay", "RobotPlayObject.ActThink.cs")));
        Assert.False(File.Exists(Path.Combine(root, "src", "GameSvr", "RobotPlay", "RobotPlayObject.DoThink.cs")));
        Assert.False(File.Exists(Path.Combine(root, "src", "GameSvr", "RobotPlay", "RobotPlayObject.AutoAvoid.cs")));
        Assert.False(File.Exists(Path.Combine(root, "src", "Robot.GameSvrAdapter", "RobotCoreRollout.cs")));
    }

    [Fact]
    public void AuthoritativeDecisionHasOneBoundedWorldInputCallChain()
    {
        string root = FindRepositoryRoot();
        string lifecycle = Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.Base.cs");
        string shared = Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        string engine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        string buffer = Read(root, "GameSvr", "Simulation", "WorldCommandBuffer.cs");

        Assert.Contains("RunSharedRobotCoreDecision();", lifecycle, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreAdapter.Decide(perception)", shared, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreCommandSink.TrySubmit", shared, StringComparison.Ordinal);
        Assert.Contains("M2Share.UserEngine.EnqueueRobotCommand(_owner, command)", shared, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.TryEnqueueRobotInput", engine, StringComparison.Ordinal);
        Assert.Contains("PlayerInputKind.RobotCommand", engine, StringComparison.Ordinal);
        Assert.Contains("robot.ApplySharedRobotCoreCommand", engine, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<PlayerInputCommand>", buffer, StringComparison.Ordinal);

        string enqueue = ExtractMethod(engine, "internal bool EnqueueRobotCommand(RobotPlayObject robot, in RobotCommand command)");
        string drain = ExtractMethod(engine, "private void DrainWorldInputs()");
        Assert.DoesNotContain("_worldCommandBuffersEnabled", enqueue, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.DrainInputs", drain, StringComparison.Ordinal);
        Assert.DoesNotContain("_worldCommandBuffersEnabled", drain, StringComparison.Ordinal);
    }

    [Fact]
    public void GameSvrPerceptionProjectsRecoveryLootAndHostDirectives()
    {
        string root = FindRepositoryRoot();
        string shared = Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");

        Assert.Contains("standardItem?.StdMode is 0 or 1 or 2 or 3", shared, StringComparison.Ordinal);
        Assert.Contains("RobotItemCapabilities.Usable | RobotItemCapabilities.Consumable", shared, StringComparison.Ordinal);
        Assert.Contains("healthItemCount++", shared, StringComparison.Ordinal);
        Assert.Contains("RobotDirectiveKind.ReturnToTown", shared, StringComparison.Ordinal);
        Assert.Contains("RobotDirectiveKind.FollowActor", shared, StringComparison.Ordinal);
        Assert.Contains("m_PointManager.GetPoint", shared, StringComparison.Ordinal);
        Assert.Contains("RobotDirectiveKind.MoveToPosition", shared, StringComparison.Ordinal);
    }

    [Fact]
    public void SharedBehaviorPriorityIsEmergencyRecoveryCombatLootDirectiveThenWander()
    {
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig
        {
            HealthItemThresholdPercent = 40,
            AttackRange = 1,
            PickUpRange = 1,
            EnableItemPickup = true,
            EnableWander = true,
            WanderIntervalTicks = 1
        });

        RobotSelfState lowHealth = new(10, 10, 20, 100, 1, 3, true, true);
        RobotVisibleActor[] actor = [new RobotVisibleActor(7, 11, 10, true, true)];
        RobotVisibleItem[] item = [new RobotVisibleItem(8, 10, 11, true)];
        RobotDirective move = new(RobotDirectiveKind.MoveToPosition, X: 20, Y: 20);
        var blackboard = new RobotBlackboard();

        RobotDecision emergency = behavior.Decide(
            new RobotObservation(1, lowHealth, actor, item, new RobotDirective(RobotDirectiveKind.ReturnToTown)),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.ReturnToTown, emergency.Kind);

        blackboard = new RobotBlackboard();
        RobotDecision recovery = behavior.Decide(
            new RobotObservation(2, lowHealth, actor, item, move),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.UseHealthItem, recovery.Kind);

        blackboard = new RobotBlackboard();
        RobotSelfState healthy = lowHealth with { Health = 100, HealthItemCount = 0, FirstHealthItemSlot = -1 };
        RobotDecision combat = behavior.Decide(
            new RobotObservation(3, healthy, actor, item, move),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.Attack, combat.Kind);

        blackboard = new RobotBlackboard();
        RobotDecision loot = behavior.Decide(
            new RobotObservation(4, healthy, ReadOnlyMemory<RobotVisibleActor>.Empty, item, move),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.PickUp, loot.Kind);

        blackboard = new RobotBlackboard();
        RobotDecision directive = behavior.Decide(
            new RobotObservation(
                5,
                healthy,
                ReadOnlyMemory<RobotVisibleActor>.Empty,
                ReadOnlyMemory<RobotVisibleItem>.Empty,
                move),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.MoveToPosition, directive.Kind);

        blackboard = new RobotBlackboard();
        RobotDecision atDestination = behavior.Decide(
            new RobotObservation(
                6,
                healthy,
                ReadOnlyMemory<RobotVisibleActor>.Empty,
                ReadOnlyMemory<RobotVisibleItem>.Empty,
                new RobotDirective(RobotDirectiveKind.MoveToPosition, X: 10, Y: 10, StopRange: 1)),
            ref blackboard);
        Assert.Equal(RobotDecisionKind.None, atDestination.Kind);
    }

    [Fact]
    public void AdminContractReportsAuthorityAndRealQueueOutcomes()
    {
        Assert.Equal("Authoritative", new AdminContracts.GameServerAdminInProcessRobotStatusDto().CoreAuthority);
        Assert.Equal("Bounded", new AdminContracts.GameServerAdminInProcessRobotStatusDto().WorldInputPipeline);
        Assert.Equal(
            new RobotCoreAuthorityMetricSnapshot(1, 1, 1),
            RecordAuthorityMetrics());
    }

    [Fact]
    public void CurrentRobotStaircaseRemainsBoundedAndWithinM10RegressionLimits()
    {
        string root = FindRepositoryRoot();
        string currentPath = Path.Combine(root, "tests", "Performance", "Results", "m11-robot-staircase-20260714.json");
        string baselinePath = Path.Combine(root, "tests", "Performance", "Results", "m10-robot-staircase-20260714.json");
        AssertUtf8WithoutBomAndLfOnly(currentPath);
        AssertUtf8WithoutBomAndLfOnly(Path.ChangeExtension(currentPath, ".csv"));

        using JsonDocument current = JsonDocument.Parse(File.ReadAllBytes(currentPath));
        using JsonDocument baseline = JsonDocument.Parse(File.ReadAllBytes(baselinePath));
        JsonElement[] currentTiers = current.RootElement.GetProperty("Tiers").EnumerateArray().ToArray();
        JsonElement[] baselineTiers = baseline.RootElement.GetProperty("Tiers").EnumerateArray().ToArray();
        Assert.Equal(new[] { 1_000, 5_000, 10_000 },
            currentTiers.Select(tier => tier.GetProperty("RobotCount").GetInt32()).ToArray());
        Assert.Equal(currentTiers.Length, baselineTiers.Length);

        for (int index = 0; index < currentTiers.Length; index++)
        {
            JsonElement tier = currentTiers[index];
            JsonElement baselineTier = baselineTiers[index];
            Assert.True(tier.GetProperty("Passed").GetBoolean());
            Assert.True(tier.GetProperty("TargetReached").GetBoolean());
            Assert.Equal(1, tier.GetProperty("SchedulerTimerCount").GetInt32());
            Assert.True(tier.GetProperty("PeakQueueDepth").GetInt32() <=
                        tier.GetProperty("QueueCapacity").GetInt32());
            Assert.Equal(0, tier.GetProperty("FinalQueueDepth").GetInt32());
            Assert.Equal(0, tier.GetProperty("ActiveSessionsAfterShutdown").GetInt32());
            Assert.True(tier.GetProperty("DecisionsPerSecond").GetDouble() >=
                        baselineTier.GetProperty("DecisionsPerSecond").GetDouble() * 0.90);
            Assert.True(tier.GetProperty("DecisionLatencyP99Milliseconds").GetDouble() <=
                        Math.Max(0.01,
                            baselineTier.GetProperty("DecisionLatencyP99Milliseconds").GetDouble() * 1.20));
        }
    }

    [Fact]
    public void M11CompletionHasAcceptedDesignReportAndCheckedTodo()
    {
        string root = FindRepositoryRoot();
        string adr = Read(root, "Architecture", "ADR", "ADR-0096-m11-authoritative-robot-core-retirement.md");
        string report = Read(root, "Performance", "Baselines", "m11-authoritative-robot-core-retirement-20260714.md");
        string todo = Read(root, "极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- 状态：已接受", adr, StringComparison.Ordinal);
        Assert.Contains("M11 权威路径专项：8/8 通过", report, StringComparison.Ordinal);
        Assert.Contains("Robot.Core：128/128 通过", report, StringComparison.Ordinal);
        Assert.Contains("GameSvr.Simulation：135/135 通过", report, StringComparison.Ordinal);
        Assert.Contains("GameSvr.ScriptCompatibility：2,044/2,044 通过", report, StringComparison.Ordinal);
        Assert.Contains("- [x] M11：删除稳定替代后的双写、影子代码和旧假人重复逻辑。", todo,
            StringComparison.Ordinal);
    }

    private static RobotCoreAuthorityMetricSnapshot RecordAuthorityMetrics()
    {
        var metrics = new RobotCoreAuthorityMetrics();
        metrics.RecordDecision();
        metrics.RecordCommand(accepted: true);
        metrics.RecordCommand(accepted: false);
        return metrics.Snapshot();
    }

    private static void AssertUtf8WithoutBomAndLfOnly(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        string content = new System.Text.UTF8Encoding(false, true).GetString(bytes);
        Assert.DoesNotContain("\r", content, StringComparison.Ordinal);
        Assert.EndsWith("\n", content, StringComparison.Ordinal);
    }

    private static IEnumerable<string> EnumerateProductionSources(string root)
    {
        string[] directories =
        [
            "GameSvr",
            "Robot.GameSvrAdapter",
            "Robot.Core",
            "AdminContracts",
            "AdminWeb"
        ];
        string[] extensions = [".cs", ".razor"];
        foreach (string directory in directories)
        {
            foreach (string path in Directory.EnumerateFiles(
                         Path.Combine(root, directory),
                         "*",
                         SearchOption.AllDirectories))
            {
                if (extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) &&
                    !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                    !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                {
                    yield return path;
                }
            }
        }
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method not found: {signature}");
        int openBrace = source.IndexOf('{', start);
        int depth = 0;
        for (int index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body not found: {signature}");
    }

    private static string Read(string root, params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(segments).ToArray()));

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

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
