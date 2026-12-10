namespace AdminContracts;

public sealed record GameServerAdminMailCompensationItemDto
{
    public string ItemName { get; init; } = string.Empty;

    public int Count { get; init; } = 1;
}

public sealed record GameServerAdminMailCompensationRequestDto
{
    public string ReceiverName { get; init; } = string.Empty;

    public string SenderName { get; init; } = "系统补偿";

    public long Gold { get; init; }

    public IReadOnlyList<GameServerAdminMailCompensationItemDto> Items { get; init; } = Array.Empty<GameServerAdminMailCompensationItemDto>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminMailCompensationResultDto
{
    public bool Success { get; init; }

    public DateTimeOffset SentAtUtc { get; init; }

    public int ParcelId { get; init; }

    public string ReceiverName { get; init; } = string.Empty;

    public string ReceiverAccount { get; init; } = string.Empty;

    public string SenderName { get; init; } = string.Empty;

    public long Gold { get; init; }

    public int ItemCount { get; init; }

    public string Reason { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public int ReceiverPendingCountBefore { get; init; }

    public int ReceiverPendingCountAfter { get; init; }

    public bool IsQueuedAfter { get; init; }

    public bool VerificationPassed { get; init; }

    public DateTimeOffset? VerifiedAtUtc { get; init; }

    public string VerificationSummary { get; init; } = string.Empty;
}
