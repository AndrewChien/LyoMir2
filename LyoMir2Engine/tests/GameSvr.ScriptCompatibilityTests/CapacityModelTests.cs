using Performance.LoadTests.Capacity;
using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CapacityModelTests
{
    [Fact]
    public void CpuCapacityUsesOnlyContiguousPassingTiersAndAppliesBudget()
    {
        int validated = CapacityModelMath.FindContiguousValidatedCapacity(
        [
            (10_000, true),
            (20_000, true),
            (30_000, false),
            (40_000, true)
        ]);

        Assert.Equal(20_000, validated);
        Assert.Equal(14_000, CapacityModelMath.ApplyCapacityBudget(validated, 0.70));
        Assert.Equal(0, CapacityModelMath.ApplyCapacityBudget(0, 0.70));
    }

    [Fact]
    public void MemoryModelFitsRetainedSlopeAndAppliesBothSafetyMargins()
    {
        CapacityMemorySample[] samples =
        [
            CreateSample(100, 100_000, 120_000),
            CreateSample(200, 200_000, 240_000),
            CreateSample(400, 400_000, 480_000)
        ];

        double managedSlope = CapacityModelMath.FitSlopeThroughOrigin(
            samples,
            static sample => sample.ManagedDeltaBytes);
        double privateSlope = CapacityModelMath.FitSlopeThroughOrigin(
            samples,
            static sample => sample.PrivateDeltaBytes);
        Assert.Equal(1_000, managedSlope, precision: 6);
        Assert.Equal(1_200, privateSlope, precision: 6);
        Assert.Equal(0, CapacityModelMath.MaximumRelativeDeviation(
            samples,
            static sample => sample.ManagedDeltaBytes,
            managedSlope), precision: 6);

        long planningBytes = CapacityModelMath.CalculatePlanningBytesPerSession(
            samples,
            managedSlope,
            privateSlope,
            safetyFactor: 1.15);
        Assert.Equal(1_380, planningBytes);
        Assert.Equal(
            (int)Math.Floor(1024d * 1024d * 1024d * 0.65 / planningBytes),
            CapacityModelMath.CalculateSessionsPerGiB(planningBytes, 0.65));
    }

    [Fact]
    public void MemoryPlanningDoesNotIgnoreLargestObservedTierDensity()
    {
        CapacityMemorySample[] samples =
        [
            CreateSample(100, 100_000, 100_000),
            CreateSample(200, 200_000, 200_000),
            CreateSample(400, 400_000, 800_000)
        ];

        long planningBytes = CapacityModelMath.CalculatePlanningBytesPerSession(
            samples,
            managedSlope: 1_000,
            privateSlope: 1_200,
            safetyFactor: 1.15);

        Assert.Equal(2_300, planningBytes);
    }

    [Fact]
    public void RobotCapacityNormalizesDecisionThroughputToTargetCadence()
    {
        int robotsPerCore = CapacityModelMath.CalculateRobotCapacityPerCore(
            decisionsPerSecondPerCore: 40_000,
            decisionIntervalMilliseconds: 50,
            cpuBudgetFraction: 0.70);

        Assert.Equal(1_400, robotsPerCore);
    }

    [Fact]
    public void OperationalFormulaCountsInProcessRobotWorldAndDecisionCosts()
    {
        double cores = CapacityModelMath.EstimateGameServerCoreRequirement(
            activeMonsters: 140_000,
            totalPlayers: 14_000,
            inProcessRobots: 700,
            entityCapacityPerCore: 70_000,
            playerCapacityPerCore: 7_000,
            robotCapacityPerCore: 700);
        long bytes = CapacityModelMath.EstimateGameServerSessionMemoryBytes(
            fixedProcessBytes: 100_000,
            humanPlayers: 10,
            inProcessRobots: 5,
            humanBytesPerSession: 20_000,
            robotBytesPerSession: 30_000);

        Assert.Equal(5, cores, precision: 6);
        Assert.Equal(450_000, bytes);
    }

    [Fact]
    public void CommittedCapacityReportKeepsRawEvidenceSafetyPolicyAndBoundaries()
    {
        string repositoryRoot = FindRepositoryRoot();
        string resultRoot = Path.Combine(repositoryRoot, "tests", "Performance", "Results");
        string reportPath = Path.Combine(resultRoot, "capacity-model-20260714.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(reportPath));
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("SourceRevision").GetString()));
        JsonElement policy = root.GetProperty("Policy");
        Assert.Equal(20, policy.GetProperty("TickP99LimitMilliseconds").GetDouble());
        Assert.Equal(0.70, policy.GetProperty("CpuBudgetFraction").GetDouble(), precision: 6);
        Assert.Equal(0.65, policy.GetProperty("MemoryBudgetFraction").GetDouble(), precision: 6);
        Assert.Equal(1.15, policy.GetProperty("MemorySlopeSafetyFactor").GetDouble(), precision: 6);

        JsonElement[] cpuProfiles = root.GetProperty("CpuProfiles").EnumerateArray().ToArray();
        Assert.Equal(["entity-ai", "player-world"], cpuProfiles
            .Select(static profile => profile.GetProperty("Id").GetString() ?? string.Empty)
            .ToArray());
        foreach (JsonElement profile in cpuProfiles)
        {
            int validated = profile.GetProperty("ValidatedCapacityPerCore").GetInt32();
            int planning = profile.GetProperty("PlanningCapacityPerCore").GetInt32();
            Assert.True(profile.GetProperty("Passed").GetBoolean());
            Assert.True(profile.GetProperty("IsLowerBound").GetBoolean());
            Assert.True(validated > 0);
            Assert.Equal((int)Math.Floor(validated * 0.70), planning);
            Assert.All(profile.GetProperty("Tiers").EnumerateArray(), tier =>
            {
                Assert.True(tier.GetProperty("Passed").GetBoolean());
                Assert.True(tier.GetProperty("StateHashStable").GetBoolean());
                Assert.True(tier.GetProperty("WorstTickP99Milliseconds").GetDouble() <= 20);
                Assert.Equal(3, tier.GetProperty("Trials").GetArrayLength());
            });
        }

        JsonElement robot = root.GetProperty("RobotProfile");
        Assert.True(robot.GetProperty("Passed").GetBoolean());
        Assert.True(robot.GetProperty("ConcurrentCapacityIsLowerBound").GetBoolean());
        Assert.Equal(10_000, robot.GetProperty("MaximumValidatedConcurrentRobots").GetInt32());
        Assert.True(robot.GetProperty("PlanningCapacityPerCore").GetInt32() > 0);
        Assert.Equal([1_000, 5_000, 10_000], robot.GetProperty("Tiers")
            .EnumerateArray()
            .Select(static tier => tier.GetProperty("RobotCount").GetInt32())
            .ToArray());

        JsonElement[] memoryProfiles = root.GetProperty("MemoryProfiles").EnumerateArray().ToArray();
        Assert.Equal(
            ["human-player-empty", "in-process-robot-empty", "protocol-robot-logic-session"],
            memoryProfiles.Select(static profile => profile.GetProperty("Id").GetString() ?? string.Empty).ToArray());
        foreach (JsonElement profile in memoryProfiles)
        {
            Assert.True(profile.GetProperty("Passed").GetBoolean());
            Assert.True(profile.GetProperty("ManagedBytesPerSessionSlope").GetDouble() > 0);
            Assert.True(profile.GetProperty("MaximumManagedRelativeDeviation").GetDouble() <= 0.15);
            Assert.True(profile.GetProperty("PlanningBytesPerSession").GetInt64() > 0);
            Assert.True(profile.GetProperty("PlanningSessionsPerGiB").GetInt32() > 0);
            Assert.Equal([256, 1_024, 4_096], profile.GetProperty("Samples")
                .EnumerateArray()
                .Select(static sample => sample.GetProperty("SessionCount").GetInt32())
                .ToArray());
            Assert.All(profile.GetProperty("Samples").EnumerateArray(), static sample =>
            {
                Assert.True(sample.GetProperty("Passed").GetBoolean());
                Assert.True(sample.GetProperty("ManagedDeltaBytes").GetInt64() > 0);
            });
        }

        Assert.Equal(5, root.GetProperty("OperationalFormulas").GetArrayLength());
        Assert.NotEmpty(root.GetProperty("GlobalLimitations").EnumerateArray());
        Assert.StartsWith("kind,profile,count,trial", File.ReadLines(
            Path.Combine(resultRoot, "capacity-model-20260714-cpu.csv")).First(), StringComparison.Ordinal);
        Assert.StartsWith("profile,count,managedBytesBefore", File.ReadLines(
            Path.Combine(resultRoot, "capacity-model-20260714-memory.csv")).First(), StringComparison.Ordinal);
    }

    private static CapacityMemorySample CreateSample(
        int count,
        long managedDelta,
        long privateDelta) => new(
        count,
        ManagedBytesBefore: 1_000_000,
        ManagedBytesAfter: 1_000_000 + managedDelta,
        managedDelta,
        PrivateBytesBefore: 10_000_000,
        PrivateBytesAfter: 10_000_000 + privateDelta,
        privateDelta,
        ThreadCountBefore: 8,
        ThreadCountAfter: 8,
        Passed: true,
        Failure: null);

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
