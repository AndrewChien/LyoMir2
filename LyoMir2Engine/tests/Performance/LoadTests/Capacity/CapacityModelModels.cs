using System.Text.Json.Serialization;

namespace Performance.LoadTests.Capacity;

internal sealed record CapacityModelOptions(
    int[] EntityCounts,
    int[] PlayerCounts,
    int[] RobotCounts,
    int[] MemoryCounts,
    int ScenarioTicks,
    int ScenarioTrials,
    int ScenarioSeed,
    double TickP99LimitMilliseconds,
    int RobotDecisionIntervalMilliseconds,
    double RobotDecisionP99LimitMilliseconds,
    int RobotDecisionsPerTier,
    int RobotTimeoutSeconds,
    double CpuBudgetFraction,
    double MemoryBudgetFraction,
    double MemorySlopeSafetyFactor,
    double ManagedLinearityTolerance,
    string OutputPath)
{
    public static CapacityModelOptions Default(string outputPath) => new(
        EntityCounts: [100_000, 200_000, 300_000, 400_000],
        PlayerCounts: [10_000, 20_000, 30_000, 40_000, 50_000],
        RobotCounts: [1_000, 5_000, 10_000],
        MemoryCounts: [256, 1_024, 4_096],
        ScenarioTicks: 256,
        ScenarioTrials: 3,
        ScenarioSeed: 20260714,
        TickP99LimitMilliseconds: 20,
        RobotDecisionIntervalMilliseconds: 50,
        RobotDecisionP99LimitMilliseconds: 1,
        RobotDecisionsPerTier: 2,
        RobotTimeoutSeconds: 180,
        CpuBudgetFraction: 0.70,
        MemoryBudgetFraction: 0.65,
        MemorySlopeSafetyFactor: 1.15,
        ManagedLinearityTolerance: 0.15,
        outputPath);
}

internal sealed record CapacityModelPolicy(
    double TickP99LimitMilliseconds,
    int RobotDecisionIntervalMilliseconds,
    double RobotDecisionP99LimitMilliseconds,
    double CpuBudgetFraction,
    double MemoryBudgetFraction,
    double MemorySlopeSafetyFactor,
    double ManagedLinearityTolerance);

internal sealed record CapacityCpuTrial(
    int Trial,
    double TickP99Milliseconds,
    double TickP999Milliseconds,
    double ElapsedMilliseconds,
    double OperationsPerSecond,
    double CpuPercent,
    long AllocatedBytes,
    int Gen2Collections,
    ulong StateHash);

internal sealed record CapacityCpuTier(
    int ActorCount,
    double WorstTickP99Milliseconds,
    double WorstTickP999Milliseconds,
    bool StateHashStable,
    bool Passed,
    string[] FailedChecks,
    IReadOnlyList<CapacityCpuTrial> Trials);

internal sealed record CapacityCpuProfile(
    string Id,
    string Name,
    string EvidenceKind,
    string CapacityUnit,
    int ValidatedCapacityPerCore,
    int PlanningCapacityPerCore,
    bool IsLowerBound,
    bool Passed,
    IReadOnlyList<CapacityCpuTier> Tiers,
    string[] Limitations);

internal sealed record CapacityRobotTier(
    int RobotCount,
    double DecisionsPerSecond,
    double DecisionLatencyP99Milliseconds,
    double CpuPercent,
    double CpuCoreEquivalents,
    double DecisionsPerSecondPerCore,
    int PeakQueueDepth,
    int QueueCapacity,
    int SchedulerTimerCount,
    bool Passed,
    string[] FailedChecks);

internal sealed record CapacityRobotProfile(
    string Id,
    string Name,
    string EvidenceKind,
    int TargetDecisionsPerSecondPerRobot,
    double ConservativeDecisionsPerSecondPerCore,
    int PlanningCapacityPerCore,
    int MaximumValidatedConcurrentRobots,
    bool ConcurrentCapacityIsLowerBound,
    bool Passed,
    IReadOnlyList<CapacityRobotTier> Tiers,
    string[] Limitations);

internal sealed record CapacityMemoryWorkerResult(
    int SchemaVersion,
    string ProfileId,
    int SessionCount,
    long ManagedBytesBefore,
    long ManagedBytesAfter,
    long PrivateBytesBefore,
    long PrivateBytesAfter,
    int ThreadCountBefore,
    int ThreadCountAfter,
    long Checksum,
    bool Passed,
    string? Failure);

internal sealed record CapacityMemorySample(
    int SessionCount,
    long ManagedBytesBefore,
    long ManagedBytesAfter,
    long ManagedDeltaBytes,
    long PrivateBytesBefore,
    long PrivateBytesAfter,
    long PrivateDeltaBytes,
    int ThreadCountBefore,
    int ThreadCountAfter,
    bool Passed,
    string? Failure);

internal sealed record CapacityMemoryProfile(
    string Id,
    string Name,
    string EvidenceKind,
    double ManagedBytesPerSessionSlope,
    double PrivateBytesPerSessionSlope,
    double MaximumManagedRelativeDeviation,
    double MaximumPrivateRelativeDeviation,
    long PlanningBytesPerSession,
    int PlanningSessionsPerGiB,
    long FixedProcessPrivateBytes,
    bool Passed,
    IReadOnlyList<CapacityMemorySample> Samples,
    string[] Limitations);

internal sealed partial record CapacityModelReport(
    int SchemaVersion,
    string SourceRevision,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    EnvironmentMetadata Environment,
    CapacityModelOptions Options,
    CapacityModelPolicy Policy,
    IReadOnlyList<CapacityCpuProfile> CpuProfiles,
    CapacityRobotProfile RobotProfile,
    IReadOnlyList<CapacityMemoryProfile> MemoryProfiles,
    string[] OperationalFormulas,
    string[] GlobalLimitations,
    bool Passed)
{
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(CapacityModelReport))]
    [JsonSerializable(typeof(CapacityMemoryWorkerResult))]
    internal partial class CapacityModelJsonContext : JsonSerializerContext;
}
