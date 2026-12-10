namespace AdminContracts;

public sealed record GameServerAdminMailParcelListItemDto
{
    public int ParcelId { get; init; }

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public string ReceiverName { get; init; } = string.Empty;

    public string SenderName { get; init; } = string.Empty;

    public long Gold { get; init; }

    public bool Stamped { get; init; }

    public int ItemKindCount { get; init; }

    public int ItemCount { get; init; }

    public string ItemSummary { get; init; } = string.Empty;
}

public sealed record GameServerAdminMailParcelListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Keyword { get; init; } = string.Empty;

    public int Take { get; init; }

    public bool PersistenceAvailable { get; init; }

    public string PersistenceProvider { get; init; } = string.Empty;

    public string PersistenceTarget { get; init; } = string.Empty;

    public int TotalCount { get; init; }

    public int ReturnedCount { get; init; }

    public long PendingGoldTotal { get; init; }

    public int PendingItemCount { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminMailParcelListItemDto> Items { get; init; } = Array.Empty<GameServerAdminMailParcelListItemDto>();
}
