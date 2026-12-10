namespace AdminContracts;

public sealed record GameServerOverloadAuditEventDto
{
    public string EventId { get; init; } = string.Empty;

    public long Sequence { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public int ProcessId { get; init; }

    public string Stage { get; init; } = string.Empty;

    public long Version { get; init; }

    public int BeforeLevel { get; init; }

    public string BeforeState { get; init; } = string.Empty;

    public int AfterLevel { get; init; }

    public string AfterState { get; init; } = string.Empty;

    public bool Recovery { get; init; }

    public long WorldTick { get; init; }

    public string Actor { get; init; } = "OverloadController";

    public string Reason { get; init; } = string.Empty;

    public IReadOnlyList<string> Signals { get; init; } = Array.Empty<string>();

    public GameServerOverloadActionsDto? AppliedActions { get; init; }
}

public sealed record GameServerOverloadAuditSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Status { get; init; } = "Starting";

    public bool LoadedExistingRecords { get; init; }

    public int QueueCapacity { get; init; }

    public int QueueDepth { get; init; }

    public long MaxFileBytes { get; init; }

    public int RetainedFileCount { get; init; }

    public long ActiveFileBytes { get; init; }

    public long EnqueuedTotal { get; init; }

    public long WrittenTotal { get; init; }

    public long DroppedTotal { get; init; }

    public long WriteFailuresTotal { get; init; }

    public long MalformedRecordsTotal { get; init; }

    public DateTimeOffset? LastWriteAtUtc { get; init; }

    public DateTimeOffset? LastFailureAtUtc { get; init; }

    public string LastFailure { get; init; } = string.Empty;

    public IReadOnlyList<GameServerOverloadAuditEventDto> Items { get; init; } =
        Array.Empty<GameServerOverloadAuditEventDto>();
}
