using System.Text.Json.Serialization;

namespace Performance.LoadTests.Concurrency;

internal sealed record ConcurrencyGateOptions(
    int WorkerCount,
    int ContentionIterationsPerThread,
    int PoolIterationsPerThread,
    int ExecutorIterationsPerThread,
    int Trials,
    int TimeoutSeconds,
    string OutputPath)
{
    public static ConcurrencyGateOptions Default(string outputPath) => new(
        WorkerCount: Math.Clamp(Environment.ProcessorCount, 4, 16),
        ContentionIterationsPerThread: 50_000,
        PoolIterationsPerThread: 20_000,
        ExecutorIterationsPerThread: 1_000,
        Trials: 3,
        TimeoutSeconds: 60,
        outputPath);
}

internal sealed record ContentionTrialResult(
    string Implementation,
    int Trial,
    long Operations,
    double ElapsedMilliseconds,
    long MonitorContentions,
    ulong FinalStateHash,
    bool Completed,
    string[] Errors);

internal sealed record LockContentionGateResult(
    IReadOnlyList<ContentionTrialResult> Trials,
    double LegacyMedianContentions,
    double CurrentMedianContentions,
    double LegacyContentionsPerMillionOperations,
    double CurrentContentionsPerMillionOperations,
    double ContentionReductionPercent,
    bool FinalStatesEquivalent,
    bool Passed,
    string[] FailedChecks);

internal sealed record SerialExecutorStressResult(
    long OuterOperations,
    long NestedOperations,
    int MaximumConcurrentOperations,
    int FinalPendingCount,
    double ElapsedMilliseconds,
    bool Completed,
    bool Passed,
    string[] FailedChecks);

internal sealed record ObjectPoolStressResult(
    long SocketRentReturns,
    long AoeRentReturns,
    int SocketCapacity,
    int FinalSocketAvailable,
    int AoeCapacity,
    int FinalAoeAvailable,
    long SocketResetCount,
    bool StaleAoeLeaseRejected,
    double ElapsedMilliseconds,
    bool Completed,
    bool Passed,
    string[] FailedChecks);

internal sealed record PathWorkerStressResult(
    long TargetRequests,
    long AcceptedRequests,
    long ConsumedResults,
    long DroppedResults,
    int DuplicateResults,
    int InvalidResults,
    int FinalPendingRequests,
    int FinalPendingResults,
    double ElapsedMilliseconds,
    bool Completed,
    bool Passed,
    string[] FailedChecks);

internal sealed record OwnershipBoundaryResult(
    bool ForeignRobotWriterRejected,
    bool WorkerOwnedPathDirectExecutionRejected,
    bool Passed,
    string[] FailedChecks);

internal sealed record LockDiagnosticsGateResult(
    long Acquisitions,
    long OrderViolations,
    long LongHolds,
    long RecordedEvents,
    bool Passed,
    string[] FailedChecks);

internal sealed partial record ConcurrencyGateReport(
    int SchemaVersion,
    string SourceRevision,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    EnvironmentMetadata Environment,
    ConcurrencyGateOptions Options,
    LockContentionGateResult LockContention,
    SerialExecutorStressResult SerialExecutor,
    ObjectPoolStressResult ObjectPools,
    PathWorkerStressResult PathWorker,
    OwnershipBoundaryResult OwnershipBoundaries,
    LockDiagnosticsGateResult LockDiagnostics,
    bool Passed,
    string[] FailedChecks)
{
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(ConcurrencyGateReport))]
    internal partial class ConcurrencyGateJsonContext : JsonSerializerContext;
}
