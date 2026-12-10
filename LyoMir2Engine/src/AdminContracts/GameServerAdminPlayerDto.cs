namespace AdminContracts;

public sealed record GameServerAdminPlayerListItemDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Level { get; init; }

    public int ReLevel { get; init; }

    public int Job { get; init; }

    public string JobName { get; init; } = string.Empty;

    public long Experience { get; init; }

    public long MaxExperience { get; init; }

    public long Gold { get; init; }

    public long GameGold { get; init; }

    public long GamePoint { get; init; }

    public int PkPoint { get; init; }

    public int Hp { get; init; }

    public int MaxHp { get; init; }

    public int Mp { get; init; }

    public int MaxMp { get; init; }

    public int AttackMin { get; init; }

    public int AttackMax { get; init; }

    public int MagicMin { get; init; }

    public int MagicMax { get; init; }

    public int TaoMin { get; init; }

    public int TaoMax { get; init; }

    public long CombatScore { get; init; }

    public int Permission { get; init; }

    public string IpAddress { get; init; } = string.Empty;

    public bool IsAdminMode { get; init; }

    public bool IsGhost { get; init; }

    public bool IsDeath { get; init; }
}

public sealed record GameServerAdminPlayerListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalCount { get; init; }

    public IReadOnlyList<GameServerAdminPlayerListItemDto> Items { get; init; } = Array.Empty<GameServerAdminPlayerListItemDto>();
}

public sealed record GameServerAdminPlayerKickRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminPlayerKickResultDto
{
    public bool Success { get; init; }

    public DateTimeOffset RequestedAtUtc { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string Reason { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public bool WasOnlineBefore { get; init; }

    public bool StillOnlineAfter { get; init; }

    public bool VerificationPassed { get; init; }

    public DateTimeOffset? VerifiedAtUtc { get; init; }

    public string VerificationSummary { get; init; } = string.Empty;
}
