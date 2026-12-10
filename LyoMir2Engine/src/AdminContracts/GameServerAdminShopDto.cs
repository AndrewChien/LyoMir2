namespace AdminContracts;

public sealed record GameServerAdminShopItemDto
{
    public byte ClassId { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public ushort Looks { get; init; }

    public uint Price { get; init; }

    public ushort Shape1 { get; init; }

    public ushort Shape2 { get; init; }

    public bool AllowGift { get; init; }

    public string Explain { get; init; } = string.Empty;
}

public sealed record GameServerAdminShopSaleItemDto
{
    public string ItemName { get; init; } = string.Empty;

    public uint Price { get; init; }

    public string Explain { get; init; } = string.Empty;
}

public sealed record GameServerAdminShopCatalogDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Keyword { get; init; } = string.Empty;

    public int? ClassFilter { get; init; }

    public bool GiftOnly { get; init; }

    public int Take { get; init; }

    public string ShopItemPath { get; init; } = string.Empty;

    public string SaleItemPath { get; init; } = string.Empty;

    public bool ShopItemFileExists { get; init; }

    public bool SaleItemFileExists { get; init; }

    public DateTimeOffset? ShopItemLastModifiedUtc { get; init; }

    public DateTimeOffset? SaleItemLastModifiedUtc { get; init; }

    public int TotalShopItemCount { get; init; }

    public int ReturnedShopItemCount { get; init; }

    public int TotalSaleItemCount { get; init; }

    public int ReturnedSaleItemCount { get; init; }

    public int DistinctClassCount { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminShopItemDto> ShopItems { get; init; } = Array.Empty<GameServerAdminShopItemDto>();

    public IReadOnlyList<GameServerAdminShopSaleItemDto> SaleItems { get; init; } = Array.Empty<GameServerAdminShopSaleItemDto>();
}
