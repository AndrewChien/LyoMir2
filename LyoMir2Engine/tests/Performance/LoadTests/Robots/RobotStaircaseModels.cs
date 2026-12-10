using System.Text.Json.Serialization;

namespace Performance.LoadTests.Robots;

internal sealed record RobotStaircaseOptions(
    int[] RobotCounts,
    int DecisionsPerRobot,
    int DecisionIntervalMilliseconds,
    int ActionRatePerSecond,
    int TimeoutSeconds,
    string OutputPath)
{
    public static RobotStaircaseOptions Default(string outputPath) => new(
        [1000, 5000, 10000],
        DecisionsPerRobot: 2,
        DecisionIntervalMilliseconds: 50,
        ActionRatePerSecond: 100000,
        TimeoutSeconds: 180,
        outputPath);
}

internal sealed record RobotStaircaseTierResult(
    int RobotCount,
    long TargetDecisions,
    long ProcessedDecisions,
    long CommandsProduced,
    long SchedulerTicks,
    double ElapsedMilliseconds,
    double DecisionsPerSecond,
    double DecisionLatencyP50Milliseconds,
    double DecisionLatencyP95Milliseconds,
    double DecisionLatencyP99Milliseconds,
    double DecisionLatencyP999Milliseconds,
    double CpuPercent,
    long AllocatedBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    long PrivateMemoryBeforeBytes,
    long PrivateMemoryAfterSetupBytes,
    long PeakPrivateMemoryBytes,
    double EstimatedSetupBytesPerRobot,
    int ThreadCountBefore,
    int PeakThreadCount,
    int ThreadCountAfter,
    int SchedulerTimerCount,
    int QueueCapacity,
    int PeakQueueDepth,
    int FinalQueueDepth,
    long ThrottledActionCount,
    int ActiveSessionsBeforeShutdown,
    int ActiveSessionsAfterShutdown,
    bool TargetReached,
    bool Passed,
    string[] FailedChecks);

internal sealed partial record RobotStaircaseReport(
    int SchemaVersion,
    string SourceRevision,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    EnvironmentMetadata Environment,
    RobotStaircaseOptions Options,
    IReadOnlyList<RobotStaircaseTierResult> Tiers,
    bool Passed)
{
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(RobotStaircaseReport))]
    internal partial class RobotStaircaseJsonContext : JsonSerializerContext;
}
