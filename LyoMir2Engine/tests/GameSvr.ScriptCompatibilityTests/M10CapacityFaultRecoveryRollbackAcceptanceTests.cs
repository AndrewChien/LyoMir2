using GameSvr.Simulation;
using System.Reflection;
using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M10CapacityFaultRecoveryRollbackAcceptanceTests
{
    private const string EvidenceRevision = "31d1ad1c04597363524bb395e2b155fae440549c";

    [Fact]
    public void CurrentRobotStaircaseProvesAllThreeBoundedCapacityTiers()
    {
        AssertUtf8WithoutBomAndLfOnly(
            "Performance", "Results", "m10-robot-staircase-20260714.json");
        AssertUtf8WithoutBomAndLfOnly(
            "Performance", "Results", "m10-robot-staircase-20260714.csv");
        using JsonDocument report = ReadJson("Performance", "Results", "m10-robot-staircase-20260714.json");
        JsonElement root = report.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.EndsWith(EvidenceRevision, root.GetProperty("SourceRevision").GetString(),
            StringComparison.Ordinal);
        Assert.Equal("Release", root.GetProperty("Environment").GetProperty("BuildConfiguration").GetString());
        Assert.True(root.GetProperty("Passed").GetBoolean());

        JsonElement[] tiers = root.GetProperty("Tiers").EnumerateArray().ToArray();
        Assert.Equal(new[] { 1_000, 5_000, 10_000 },
            tiers.Select(tier => tier.GetProperty("RobotCount").GetInt32()).ToArray());
        Assert.All(tiers, tier =>
        {
            Assert.True(tier.GetProperty("Passed").GetBoolean());
            Assert.True(tier.GetProperty("TargetReached").GetBoolean());
            Assert.True(tier.GetProperty("ProcessedDecisions").GetInt64()
                >= tier.GetProperty("TargetDecisions").GetInt64());
            Assert.Equal(1, tier.GetProperty("SchedulerTimerCount").GetInt32());
            Assert.True(tier.GetProperty("PeakQueueDepth").GetInt32()
                <= tier.GetProperty("QueueCapacity").GetInt32());
            Assert.Equal(0, tier.GetProperty("FinalQueueDepth").GetInt32());
            Assert.Equal(0, tier.GetProperty("ActiveSessionsAfterShutdown").GetInt32());
            Assert.Empty(tier.GetProperty("FailedChecks").EnumerateArray());
        });

        string[] csv = ReadLines("Performance", "Results", "m10-robot-staircase-20260714.csv");
        Assert.Equal(4, csv.Length);
        Assert.StartsWith("robotCount,targetDecisions,processedDecisions", csv[0],
            StringComparison.Ordinal);
    }

    [Fact]
    public void CurrentCapacityModelProvesCpuMemoryAndRobotLowerBounds()
    {
        AssertUtf8WithoutBomAndLfOnly(
            "Performance", "Results", "m10-capacity-model-20260714.json");
        AssertUtf8WithoutBomAndLfOnly(
            "Performance", "Results", "m10-capacity-model-20260714-cpu.csv");
        AssertUtf8WithoutBomAndLfOnly(
            "Performance", "Results", "m10-capacity-model-20260714-memory.csv");
        using JsonDocument report = ReadJson("Performance", "Results", "m10-capacity-model-20260714.json");
        JsonElement root = report.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.EndsWith(EvidenceRevision, root.GetProperty("SourceRevision").GetString(),
            StringComparison.Ordinal);
        Assert.True(root.GetProperty("Passed").GetBoolean());

        JsonElement[] cpuProfiles = root.GetProperty("CpuProfiles").EnumerateArray().ToArray();
        Assert.Equal(new[] { "entity-ai", "player-world" },
            cpuProfiles.Select(profile => profile.GetProperty("Id").GetString()).ToArray());
        Assert.All(cpuProfiles, profile =>
        {
            Assert.True(profile.GetProperty("Passed").GetBoolean());
            Assert.True(profile.GetProperty("IsLowerBound").GetBoolean());
            Assert.True(profile.GetProperty("PlanningCapacityPerCore").GetInt32() > 0);
            Assert.All(profile.GetProperty("Tiers").EnumerateArray(),
                tier => Assert.True(tier.GetProperty("Passed").GetBoolean()));
            Assert.NotEmpty(profile.GetProperty("Limitations").EnumerateArray());
        });

        JsonElement robot = root.GetProperty("RobotProfile");
        Assert.True(robot.GetProperty("Passed").GetBoolean());
        Assert.True(robot.GetProperty("ConcurrentCapacityIsLowerBound").GetBoolean());
        Assert.Equal(10_000, robot.GetProperty("MaximumValidatedConcurrentRobots").GetInt32());
        Assert.True(robot.GetProperty("PlanningCapacityPerCore").GetInt32() > 0);

        JsonElement[] memoryProfiles = root.GetProperty("MemoryProfiles").EnumerateArray().ToArray();
        Assert.Equal(3, memoryProfiles.Length);
        Assert.All(memoryProfiles, profile =>
        {
            Assert.True(profile.GetProperty("Passed").GetBoolean());
            Assert.True(profile.GetProperty("PlanningBytesPerSession").GetInt64() > 0);
            Assert.True(profile.GetProperty("PlanningSessionsPerGiB").GetInt64() > 0);
            Assert.Equal(new[] { 256, 1_024, 4_096 },
                profile.GetProperty("Samples").EnumerateArray()
                    .Select(sample => sample.GetProperty("SessionCount").GetInt32())
                    .ToArray());
            Assert.NotEmpty(profile.GetProperty("Limitations").EnumerateArray());
        });
        Assert.NotEmpty(root.GetProperty("GlobalLimitations").EnumerateArray());

        string[] cpuCsv = ReadLines("Performance", "Results", "m10-capacity-model-20260714-cpu.csv");
        string[] memoryCsv = ReadLines("Performance", "Results", "m10-capacity-model-20260714-memory.csv");
        Assert.True(cpuCsv.Length > 4);
        Assert.Equal(10, memoryCsv.Length);
        Assert.StartsWith("kind,profile,count,trial", cpuCsv[0], StringComparison.Ordinal);
        Assert.StartsWith("profile,count,managedBytesBefore", memoryCsv[0], StringComparison.Ordinal);
    }

    [Fact]
    public void FaultRecoveryAndRollbackDrillsRemainExecutableTests()
    {
        AssertFact(
            typeof(PersistenceWriteQueueTests),
            "SlowOrDisconnectedPersistenceCannotStopWorldTicksAndBacklogIsBounded");
        AssertFact(
            typeof(GameOverloadProtectionTests),
            "FourLevelPolicyEntersWithDelayThrottlesAdmissionsAndRecoversOneStepAtATime");
        AssertFact(
            typeof(GameOverloadAuditLedgerTests),
            "JsonLinesRotateRecoverAndPreserveRequestedAppliedRecoveryEvidence");
        AssertFact(
            typeof(RobotSharedCoreIntegrationTests),
            "AuthorityModeCannotBeDisabledOrShadowed");
        AssertFact(
            typeof(RobotSharedCoreIntegrationTests),
            "SharedCoreCheckpointRestoresAcrossRobotRecreationWithStableIdentity");
    }

    [Fact]
    public void EcsRolloutMatrixRemainsWhileRobotCoreIsPermanentlyAuthoritative()
    {
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<MonsterEcsRolloutMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<MonsterAiSchedulerMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<MonsterPathfindingRolloutMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<BuffSchedulerRolloutMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<VisibilityGridRolloutMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<CombatPipelineRolloutMode>());
        Assert.Equal(new[] { "Disabled", "Shadow", "Authority" },
            Enum.GetNames<CombatDomainEventRolloutMode>());
        string shared = ReadText("GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        Assert.DoesNotContain("Rollout", shared, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreCommandSink.TrySubmit", shared, StringComparison.Ordinal);
    }

    [Fact]
    public void M10CompletionRecordsCapacityFaultRecoveryAndRollbackBoundaries()
    {
        string todo = ReadText("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- [x] M10：扩大灰度范围，完成容量、故障、恢复和回滚演练。", todo,
            StringComparison.Ordinal);
        Assert.Contains("M9 后的报告编码修复提交上重跑", todo, StringComparison.Ordinal);
        Assert.Contains("Disabled/Shadow/Authority", todo, StringComparison.Ordinal);
    }

    private static void AssertFact(Type type, string methodName)
    {
        MethodInfo? method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(method);
        Assert.NotNull(method.GetCustomAttribute<FactAttribute>());
    }

    private static void AssertUtf8WithoutBomAndLfOnly(params string[] segments)
    {
        byte[] bytes = File.ReadAllBytes(RepositoryPath(segments));
        Assert.False(bytes.Length >= 3
            && bytes[0] == 0xEF
            && bytes[1] == 0xBB
            && bytes[2] == 0xBF);
        string content = new System.Text.UTF8Encoding(false, true).GetString(bytes);
        Assert.DoesNotContain("\r", content, StringComparison.Ordinal);
        Assert.EndsWith("\n", content, StringComparison.Ordinal);
    }

    private static JsonDocument ReadJson(params string[] segments) =>
        JsonDocument.Parse(File.ReadAllBytes(RepositoryPath(segments)));

    private static string[] ReadLines(params string[] segments) =>
        File.ReadAllLines(RepositoryPath(segments));

    private static string ReadText(params string[] segments) =>
        File.ReadAllText(RepositoryPath(segments));

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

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
