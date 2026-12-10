namespace AdminContracts;

public sealed record GameServerAdminAnnouncementRequestDto
{
    public string Message { get; init; } = string.Empty;

    public string MessageType { get; init; } = "Notice";
}

public sealed record GameServerAdminAnnouncementResultDto
{
    public bool Success { get; init; }

    public DateTimeOffset SentAtUtc { get; init; }

    public string Message { get; init; } = string.Empty;

    public string MessageType { get; init; } = string.Empty;

    public int TargetPlayerCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public int OnlinePlayerCountBefore { get; init; }

    public int OnlinePlayerCountAfter { get; init; }

    public bool TargetCountMatchesOnlineBefore { get; init; }

    public bool VerificationPassed { get; init; }

    public DateTimeOffset? VerifiedAtUtc { get; init; }

    public string VerificationSummary { get; init; } = string.Empty;
}
