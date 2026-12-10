namespace AdminContracts;

public sealed record GameServerAdminMetricsSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public double WindowSeconds { get; init; }

    public GameServerAdminServiceMetricsDto Service { get; init; } = new();

    public GameServerAdminThroughputMetricsDto Throughput { get; init; } = new();

    public GameServerAdminTickMetricsDto Tick { get; init; } = new();

    public GameServerAdminEntityMetricsDto Entities { get; init; } = new();

    public GameServerAdminMessageMetricsDto Messages { get; init; } = new();

    public GameServerAdminGcMetricsDto Gc { get; init; } = new();

    public GameServerAdminQueueMetricsDto Queues { get; init; } = new();

    public GameServerAdminDatabaseMetricsDto Database { get; init; } = new();

    public GameServerAdminShardMetricsDto Shards { get; init; } = new();

    public GameServerAdminAlertsDto Alerts { get; init; } = new();

    public GameServerOverloadSnapshotDto Overload { get; init; } = new();
}

public sealed record GameServerAdminServiceMetricsDto
{
    public string ServiceName { get; init; } = "GameSvr";

    public int ProcessId { get; init; }

    public double UptimeSeconds { get; init; }

    public double TotalProcessorTimeSeconds { get; init; }

    public long WorkingSetBytes { get; init; }

    public long PrivateMemoryBytes { get; init; }

    public int ThreadCount { get; init; }

    public int LogicalProcessorCount { get; init; }
}

public sealed record GameServerAdminThroughputMetricsDto
{
    public double TicksPerSecond { get; init; }

    public double WorldInputsPerSecond { get; init; }

    public double WorldOutputsPerSecond { get; init; }

    public double NetworkMessagesReceivedPerSecond { get; init; }

    public double NetworkMessagesSentPerSecond { get; init; }

    public double NetworkBytesSentPerSecond { get; init; }

    public double DatabaseSavesPerSecond { get; init; }

    public double ShardWorkItemsPerSecond { get; init; }
}

public sealed record GameServerAdminTickMetricsDto
{
    public long Total { get; init; }

    public double LastDurationMilliseconds { get; init; }

    public double MaximumDurationMilliseconds { get; init; }

    public long CatchUpTotal { get; init; }

    public long SkippedTotal { get; init; }

    public GameServerAdminLatencyWindowDto Latency { get; init; } = new();
}

public sealed record GameServerAdminEntityMetricsDto
{
    public int OnlinePlayers { get; init; }

    public int TotalPlayers { get; init; }

    public int AiPlayers { get; init; }

    public int LoadedMaps { get; init; }

    public int MonsterDefinitions { get; init; }

    public int ActiveMonsters { get; init; }

    public int MonsterSpawns { get; init; }

    public int Merchants { get; init; }

    public int Npcs { get; init; }

    public int MagicEvents { get; init; }
}

public sealed record GameServerAdminMessageMetricsDto
{
    public long WorldInputsEnqueuedTotal { get; init; }

    public long WorldInputsRejectedTotal { get; init; }

    public long WorldOutputsEnqueuedTotal { get; init; }

    public long WorldOutputsRejectedTotal { get; init; }

    public long NetworkMessagesEnqueuedTotal { get; init; }

    public long NetworkMessagesReceivedTotal { get; init; }

    public long NetworkMessagesSentTotal { get; init; }

    public long NetworkMessagesRejectedTotal { get; init; }

    public long NetworkBytesSentTotal { get; init; }

    public long NetworkBytesRejectedTotal { get; init; }

    public long LogMessagesDroppedTotal { get; init; }
}

public sealed record GameServerAdminGcMetricsDto
{
    public long ManagedHeapBytes { get; init; }

    public long TotalCommittedBytes { get; init; }

    public long FragmentedBytes { get; init; }

    public long TotalAllocatedBytes { get; init; }

    public long MemoryLoadBytes { get; init; }

    public int Gen0Collections { get; init; }

    public int Gen1Collections { get; init; }

    public int Gen2Collections { get; init; }

    public double PauseTimePercentage { get; init; }

    public long PinnedObjectCount { get; init; }

    public long FinalizationPendingCount { get; init; }

    public long LastObservedCollectionIndex { get; init; }

    public long PauseObservationMissedCollections { get; init; }

    public GameServerAdminLatencyWindowDto PauseLatency { get; init; } = new();
}

public sealed record GameServerAdminQueueMetricsDto
{
    public int WorldInputDepth { get; init; }

    public int WorldOutputDepth { get; init; }

    public long WorldOutputBytes { get; init; }

    public int NetworkSendDepth { get; init; }

    public long NetworkSendBytes { get; init; }

    public int NetworkReceiveDepth { get; init; }

    public int DatabaseSaveDepth { get; init; }

    public int LogDepth { get; init; }

    public int ShardWorkDepth { get; init; }
}

public sealed record GameServerAdminDatabaseMetricsDto
{
    public string Provider { get; init; } = string.Empty;

    public long SavesTotal { get; init; }

    public long FailuresTotal { get; init; }

    public int QueueDepth { get; init; }

    public double LastSaveDurationMilliseconds { get; init; }

    public double MaximumSaveDurationMilliseconds { get; init; }

    public GameServerAdminLatencyWindowDto SaveLatency { get; init; } = new();
}

public sealed record GameServerAdminShardMetricsDto
{
    public bool Enabled { get; init; }

    public int WorkerCount { get; init; }

    public int AssignedShardCount { get; init; }

    public int QueueCapacityPerWorker { get; init; }

    public int QueueDepth { get; init; }

    public long AssignmentsTotal { get; init; }

    public long WorkItemsQueuedTotal { get; init; }

    public long WorkItemsCompletedTotal { get; init; }

    public long WorkItemsRejectedTotal { get; init; }

    public long TickTimeoutsTotal { get; init; }

    public long WorkerStopTimeoutsTotal { get; init; }

    public long MetricRegistrationRejectedTotal { get; init; }

    public double LastTickDurationMilliseconds { get; init; }

    public double MaximumTickDurationMilliseconds { get; init; }

    public GameServerAdminLatencyWindowDto TickLatency { get; init; } = new();

    public IReadOnlyList<GameServerAdminShardDetailMetricsDto> Items { get; init; } =
        Array.Empty<GameServerAdminShardDetailMetricsDto>();
}

public sealed record GameServerAdminShardDetailMetricsDto
{
    public string ShardId { get; init; } = string.Empty;

    public int WorkerIndex { get; init; }

    public long WorkItemsTotal { get; init; }

    public double WorkItemsPerSecond { get; init; }

    public double LastWorkDurationMilliseconds { get; init; }

    public double MaximumWorkDurationMilliseconds { get; init; }
}

public sealed record GameServerAdminLatencyWindowDto
{
    public double RetentionSeconds { get; init; }

    public int SampleCapacity { get; init; }

    public int SampleCount { get; init; }

    public long TotalSamples { get; init; }

    public double P50Milliseconds { get; init; }

    public double P95Milliseconds { get; init; }

    public double P99Milliseconds { get; init; }

    public double P999Milliseconds { get; init; }

    public double MaximumMilliseconds { get; init; }
}

public sealed record GameServerAdminAlertsDto
{
    public string Status { get; init; } = "Normal";

    public int ActiveCount { get; init; }

    public int PendingCount { get; init; }

    public IReadOnlyList<GameServerAdminAlertDto> Items { get; init; } =
        Array.Empty<GameServerAdminAlertDto>();
}

public sealed record GameServerAdminAlertDto
{
    public string Id { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Severity { get; init; } = "Warning";

    public string State { get; init; } = "Normal";

    public bool IsActive { get; init; }

    public string Scope { get; init; } = string.Empty;

    public double ObservedValue { get; init; }

    public double Threshold { get; init; }

    public string Unit { get; init; } = string.Empty;

    public int RequiredSampleCount { get; init; }

    public int ObservedSampleCount { get; init; }

    public double RequiredDurationSeconds { get; init; }

    public double ObservedDurationSeconds { get; init; }

    public DateTimeOffset? FirstObservedAtUtc { get; init; }

    public DateTimeOffset? ActiveSinceUtc { get; init; }

    public DateTimeOffset? LastObservedAtUtc { get; init; }

    public string Message { get; init; } = string.Empty;
}
