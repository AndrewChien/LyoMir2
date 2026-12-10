namespace RobotSvr.Host;

public sealed record ProtocolRobotSessionResult(
    int Ordinal,
    long RobotId,
    string Account,
    string Character,
    bool Connected,
    bool CanceledBeforeConnect,
    long CommandCount,
    TimeSpan Elapsed,
    string? Error)
{
    public bool Failed => Error is not null;

    public bool Completed => Connected && Error is null;
}

public sealed record ProtocolRobotFleetSummary(
    ProtocolRobotWorkloadKind WorkloadKind,
    int RequestedCount,
    int ConnectedCount,
    int CompletedCount,
    int FailedCount,
    int CanceledBeforeConnectCount,
    long CommandCount,
    TimeSpan Elapsed,
    IReadOnlyList<ProtocolRobotSessionResult> Sessions)
{
    public bool GracefulShutdownCompleted { get; init; }

    public int PeakLoginQueueDepth { get; init; }

    public int PeakActionQueueDepth { get; init; }

    public long ThrottledLoginCount { get; init; }

    public long ThrottledActionCount { get; init; }
}
