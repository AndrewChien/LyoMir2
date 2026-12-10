namespace AdminContracts;

public sealed record GameServerAdminRobotFaultDto
{
    public string Source { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string Severity { get; init; } = "Warning";

    public string Message { get; init; } = string.Empty;

    public DateTimeOffset? OccurredAtUtc { get; init; }
}

public sealed record GameServerAdminRobotDecisionBudgetDto
{
    public bool Enabled { get; init; }

    public long WorldTick { get; init; }

    public int MaxDecisionsPerTick { get; init; }

    public int ScheduledThisTick { get; init; }

    public int RemainingThisTick { get; init; }

    public int LifecycleScheduledThisTick { get; init; }

    public int FastScheduledThisTick { get; init; }

    public int NormalScheduledThisTick { get; init; }

    public int SlowScheduledThisTick { get; init; }

    public long TotalScheduled { get; init; }

    public long TotalBudgetDeferred { get; init; }

    public long TotalCadenceDeferred { get; init; }

    public long TotalScheduleRejected { get; init; }
}

public sealed record GameServerAdminRobotLifecycleDto
{
    public bool UnifiedServiceEnabled { get; init; }

    public bool RuntimeStateDirty { get; init; }

    public long LastRuntimeSaveTick { get; init; }

    public long QueueOperations { get; init; }

    public long RuntimeRestoreOperations { get; init; }

    public long RuntimeSaveOperations { get; init; }

    public long CharacterLoadOperations { get; init; }

    public bool HotReloadRunning { get; init; }

    public int WatchedFileCount { get; init; }

    public int WatchedDirectoryCount { get; init; }

    public int ReloadCount { get; init; }

    public int LastReloadSucceeded { get; init; }

    public int LastReloadFailed { get; init; }

    public string LastChangedPath { get; init; } = string.Empty;
}

public sealed record GameServerAdminInProcessRobotStatusDto
{
    public bool Selected { get; init; }

    public bool Available { get; init; }

    public string State { get; init; } = "Unavailable";

    public int ActiveCount { get; init; }

    public int QueueCount { get; init; }

    public string WorldInputPipeline { get; init; } = "Bounded";

    public string CoreAuthority { get; init; } = "Authoritative";

    public long CoreDecisions { get; init; }

    public long CoreCommandsAccepted { get; init; }

    public long CoreCommandsRejected { get; init; }

    public GameServerAdminRobotDecisionBudgetDto DecisionBudget { get; init; } = new();

    public GameServerAdminRobotLifecycleDto Lifecycle { get; init; } = new();
}

public sealed record ProtocolRobotTelemetrySessionFaultDto
{
    public int Ordinal { get; init; }

    public long RobotId { get; init; }

    public string Account { get; init; } = string.Empty;

    public string Character { get; init; } = string.Empty;

    public string Error { get; init; } = string.Empty;
}

public sealed record ProtocolRobotTelemetryDocument
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public int ProcessId { get; init; }

    public string State { get; init; } = "Unknown";

    public string WorkloadKind { get; init; } = string.Empty;

    public DateTimeOffset StartedAtUtc { get; init; }

    public DateTimeOffset HeartbeatAtUtc { get; init; }

    public DateTimeOffset? FinishedAtUtc { get; init; }

    public string Endpoint { get; init; } = string.Empty;

    public int RequestedCount { get; init; }

    public int MaxConnections { get; init; }

    public int LoginRatePerSecond { get; init; }

    public int ActionRatePerSecond { get; init; }

    public int QueueCapacity { get; init; }

    public int ShutdownGraceSeconds { get; init; }

    public int ConnectedCount { get; init; }

    public int CompletedCount { get; init; }

    public int FailedCount { get; init; }

    public int CanceledBeforeConnectCount { get; init; }

    public long CommandCount { get; init; }

    public long ElapsedMilliseconds { get; init; }

    public bool? GracefulShutdownCompleted { get; init; }

    public int PeakLoginQueueDepth { get; init; }

    public int PeakActionQueueDepth { get; init; }

    public long ThrottledLoginCount { get; init; }

    public long ThrottledActionCount { get; init; }

    public string LastError { get; init; } = string.Empty;

    public IReadOnlyList<ProtocolRobotTelemetrySessionFaultDto> SessionFaults { get; init; } = Array.Empty<ProtocolRobotTelemetrySessionFaultDto>();
}

public sealed record GameServerAdminProtocolRobotStatusDto
{
    public bool Selected { get; init; }

    public bool TelemetryAvailable { get; init; }

    public bool IsStale { get; init; }

    public string State { get; init; } = "Unavailable";

    public string StatusFilePath { get; init; } = string.Empty;

    public int ProcessId { get; init; }

    public string WorkloadKind { get; init; } = string.Empty;

    public DateTimeOffset? StartedAtUtc { get; init; }

    public DateTimeOffset? HeartbeatAtUtc { get; init; }

    public DateTimeOffset? FinishedAtUtc { get; init; }

    public string Endpoint { get; init; } = string.Empty;

    public int RequestedCount { get; init; }

    public int MaxConnections { get; init; }

    public int LoginRatePerSecond { get; init; }

    public int ActionRatePerSecond { get; init; }

    public int QueueCapacity { get; init; }

    public int ShutdownGraceSeconds { get; init; }

    public int ConnectedCount { get; init; }

    public int CompletedCount { get; init; }

    public int FailedCount { get; init; }

    public int CanceledBeforeConnectCount { get; init; }

    public long CommandCount { get; init; }

    public long ElapsedMilliseconds { get; init; }

    public bool? GracefulShutdownCompleted { get; init; }

    public int PeakLoginQueueDepth { get; init; }

    public int PeakActionQueueDepth { get; init; }

    public long ThrottledLoginCount { get; init; }

    public long ThrottledActionCount { get; init; }
}

public sealed record GameServerAdminRobotHostOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string SelectedMode { get; init; } = "InProcess";

    public string ConfiguredValue { get; init; } = string.Empty;

    public bool IsExplicit { get; init; }

    public bool IsValid { get; init; } = true;

    public GameServerAdminInProcessRobotStatusDto InProcess { get; init; } = new();

    public GameServerAdminProtocolRobotStatusDto Protocol { get; init; } = new();

    public IReadOnlyList<GameServerAdminRobotFaultDto> Faults { get; init; } = Array.Empty<GameServerAdminRobotFaultDto>();
}

public static class ProtocolRobotTelemetryContract
{
    public const string StatusFileEnvironmentVariable = "LYOMIR_ROBOT_PROTOCOL_STATUS_FILE";
    public const string StaleSecondsEnvironmentVariable = "LYOMIR_ROBOT_PROTOCOL_STATUS_STALE_SECONDS";
    public const int DefaultStaleSeconds = 10;

    public static string ResolveStatusFilePath(string? configuredPath = null)
    {
        string? value = configuredPath;
        if (string.IsNullOrWhiteSpace(value))
        {
            value = Environment.GetEnvironmentVariable(StatusFileEnvironmentVariable);
        }

        if (!string.IsNullOrWhiteSpace(value))
        {
            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(value.Trim()));
        }

        return Path.Combine(Path.GetTempPath(), "LyoMir2", "robotsvr-status.json");
    }

    public static TimeSpan ResolveStaleAfter(string? configuredSeconds = null)
    {
        string? value = configuredSeconds;
        if (string.IsNullOrWhiteSpace(value))
        {
            value = Environment.GetEnvironmentVariable(StaleSecondsEnvironmentVariable);
        }

        return int.TryParse(value, out int seconds) && seconds is >= 3 and <= 300
            ? TimeSpan.FromSeconds(seconds)
            : TimeSpan.FromSeconds(DefaultStaleSeconds);
    }
}
