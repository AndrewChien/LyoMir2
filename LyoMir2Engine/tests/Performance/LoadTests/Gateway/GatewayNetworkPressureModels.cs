using System.Text.Json.Serialization;

namespace Performance.LoadTests.Gateway;

internal sealed record GatewayNetworkPressureOptions(
    int Connections,
    int MessagesPerConnection,
    int PayloadBytes,
    int Trials,
    int Seed,
    int TimeoutSeconds,
    string OutputPath)
{
    internal static GatewayNetworkPressureOptions Default(string outputPath) => new(
        Connections: 1_000,
        MessagesPerConnection: 64,
        PayloadBytes: 256,
        Trials: 3,
        Seed: 20260715,
        TimeoutSeconds: 30,
        outputPath);
}

internal sealed record GatewayNetworkPressureScenarioResult(
    string Id,
    string Name,
    int Trial,
    long Operations,
    long Accepted,
    long Rejected,
    long Disconnected,
    int PeakQueueMessages,
    long PeakQueueBytes,
    int FinalQueueMessages,
    long FinalQueueBytes,
    int LeakedConnectionStates,
    long PoolRents,
    long PoolReturns,
    double DurationMilliseconds,
    ulong StateHash,
    bool Completed,
    bool Passed,
    string FailureCategory,
    string[] FailedChecks);

internal sealed partial record GatewayNetworkPressureReport(
    int SchemaVersion,
    string RunId,
    string SourceRevision,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    EnvironmentMetadata Environment,
    GatewayNetworkPressureOptions Configuration,
    IReadOnlyList<GatewayNetworkPressureScenarioResult> Scenarios,
    bool Deterministic,
    bool Passed,
    string FailureCategory,
    string[] FailedChecks)
{
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(GatewayNetworkPressureReport))]
    internal partial class GatewayNetworkPressureJsonContext : JsonSerializerContext;
}
