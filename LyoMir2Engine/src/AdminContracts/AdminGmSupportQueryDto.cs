namespace AdminContracts;

public sealed record AdminGmMailCompensationHistoryDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Keyword { get; init; } = string.Empty;

    public int Take { get; init; }

    public int TotalMatchedCount { get; init; }

    public int ReturnedCount { get; init; }

    public IReadOnlyList<AdminGmMailCompensationHistoryItemDto> Items { get; init; } = Array.Empty<AdminGmMailCompensationHistoryItemDto>();
}

public sealed record AdminGmMailCompensationHistoryItemDto
{
    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string ClientIp { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public int ParcelId { get; init; }

    public string ReceiverName { get; init; } = string.Empty;

    public string ReceiverAccount { get; init; } = string.Empty;

    public string SenderName { get; init; } = string.Empty;

    public long Gold { get; init; }

    public int ItemCount { get; init; }

    public string ReasonPreview { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Error { get; init; } = string.Empty;
}
