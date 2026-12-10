namespace AdminContracts;

public sealed record GameServerAdminMapListItemDto
{
    public string MapName { get; init; } = string.Empty;

    public string MapDescription { get; init; } = string.Empty;

    public string MapFileName { get; init; } = string.Empty;

    public int Width { get; init; }

    public int Height { get; init; }

    public int ServerIndex { get; init; }

    public int HumanCount { get; init; }

    public int MonsterCount { get; init; }

    public int DynamicVariableCount { get; init; }

    public bool IsSafeZone { get; init; }

    public bool IsFightZone { get; init; }

    public bool IsFight3Zone { get; init; }

    public bool IsDarkness { get; init; }

    public bool NoReconnect { get; init; }

    public string NoReconnectMapName { get; init; } = string.Empty;
}

public sealed record GameServerAdminMapListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalCount { get; init; }

    public IReadOnlyList<GameServerAdminMapListItemDto> Items { get; init; } = Array.Empty<GameServerAdminMapListItemDto>();
}
