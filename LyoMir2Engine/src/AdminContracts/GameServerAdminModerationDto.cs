namespace AdminContracts;

public static class GameServerAdminModerationOperations
{
    public const string MuteCharacter = "MuteCharacter";
    public const string UnmuteCharacter = "UnmuteCharacter";
    public const string BanAccount = "BanAccount";
    public const string UnbanAccount = "UnbanAccount";
    public const string BanCharacter = "BanCharacter";
    public const string UnbanCharacter = "UnbanCharacter";
}

public sealed record GameServerAdminModerationStateDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public IReadOnlyList<string> MutedCharacters { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> DeniedAccounts { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> DeniedCharacters { get; init; } = Array.Empty<string>();
}

public sealed record GameServerAdminModerationActionRequestDto
{
    public string Operation { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public bool KickOnline { get; init; } = true;
}

public sealed record GameServerAdminModerationActionResultDto
{
    public bool Success { get; init; }

    public bool Changed { get; init; }

    public DateTimeOffset AppliedAtUtc { get; init; }

    public string Operation { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public int KickedOnlineCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public bool WasListedBefore { get; init; }

    public bool ExpectedListedAfter { get; init; }

    public bool IsListedAfter { get; init; }

    public bool VerificationPassed { get; init; }

    public DateTimeOffset? VerifiedAtUtc { get; init; }

    public string VerificationSummary { get; init; } = string.Empty;
}
