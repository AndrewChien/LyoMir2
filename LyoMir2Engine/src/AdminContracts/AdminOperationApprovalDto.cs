namespace AdminContracts;

public sealed record AdminOperationApprovalQueryDto
{
    public int Take { get; init; } = 1000;

    public DateTimeOffset? FromUtc { get; init; }

    public DateTimeOffset? ToUtc { get; init; }

    public string Source { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Keyword { get; init; } = string.Empty;
}

public sealed record AdminOperationApprovalLedgerDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int LoadedAuditCount { get; init; }

    public int FilteredCount { get; init; }

    public int ActiveCount { get; init; }

    public int ReviewCount { get; init; }

    public int InProgressCount { get; init; }

    public int RetryCount { get; init; }

    public int ClosedCount { get; init; }

    public int OverdueCount { get; init; }

    public int TicketLinkedCount { get; init; }

    public int GmCount { get; init; }

    public int RuntimeCount { get; init; }

    public int RobotCount { get; init; }

    public int ServiceCount { get; init; }

    public int EnvirCount { get; init; }

    public int BackupRestoreCount { get; init; }

    public IReadOnlyList<AdminOperationApprovalItemDto> Items { get; init; } = Array.Empty<AdminOperationApprovalItemDto>();

    public IReadOnlyList<AdminOperationApprovalRecordDto> RecentEvents { get; init; } = Array.Empty<AdminOperationApprovalRecordDto>();
}

public sealed record AdminOperationApprovalItemDto
{
    public string ApprovalId { get; init; } = string.Empty;

    public int Version { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string SourceName { get; init; } = string.Empty;

    public string OperationName { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string TicketId { get; init; } = string.Empty;

    public string TicketSummary { get; init; } = string.Empty;

    public string ReviewNote { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public DateTimeOffset? FollowUpAtUtc { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string ClientIp { get; init; } = string.Empty;

    public string LastActor { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string Diff { get; init; } = string.Empty;

    public string BeforeSnapshot { get; init; } = string.Empty;

    public string AfterSnapshot { get; init; } = string.Empty;

    public string Exception { get; init; } = string.Empty;
}

public sealed record AdminOperationApprovalRecordDto
{
    public string ApprovalId { get; init; } = string.Empty;

    public int Version { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string SourceName { get; init; } = string.Empty;

    public string OperationName { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string TicketId { get; init; } = string.Empty;

    public string TicketSummary { get; init; } = string.Empty;

    public string ReviewNote { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public DateTimeOffset? FollowUpAtUtc { get; init; }

    public string LastActor { get; init; } = string.Empty;
}

public sealed record AdminOperationApprovalUpdateRequestDto
{
    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string SourceName { get; init; } = string.Empty;

    public string OperationName { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public string TicketId { get; init; } = string.Empty;

    public string TicketSummary { get; init; } = string.Empty;

    public string ReviewNote { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public DateTimeOffset? FollowUpAtUtc { get; init; }
}
