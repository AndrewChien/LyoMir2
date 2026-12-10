namespace AdminContracts;

public sealed record GameServerAdminNpcListItemDto
{
    public string Kind { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string FilePath { get; init; } = string.Empty;

    public string ScriptPath { get; init; } = string.Empty;

    public string ScriptName { get; init; } = string.Empty;

    public int Flag { get; init; }

    public bool IsHide { get; init; }

    public bool IsFixedHideMode { get; init; }

    public bool IsGhost { get; init; }

    public bool IsMapQuestRuntime { get; init; }

    public bool IsCastle { get; init; }

    public bool CanMove { get; init; }

    public int MoveTimeSeconds { get; init; }

    public int PriceRate { get; init; }
}

public sealed record GameServerAdminNpcListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalCount { get; init; }

    public int MerchantCount { get; init; }

    public int NpcCount { get; init; }

    public IReadOnlyList<GameServerAdminNpcListItemDto> Items { get; init; } = Array.Empty<GameServerAdminNpcListItemDto>();
}
