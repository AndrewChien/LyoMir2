namespace AdminContracts;

public sealed record GameServerAdminRuntimeSummaryDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int OnlinePlayerCount { get; init; }

    public int TotalPlayerCount { get; init; }

    public int LoadedPlayerCount { get; init; }

    public int AiPlayerCount { get; init; }

    public int AiQueueCount { get; init; }

    public int MapCount { get; init; }

    public int MonsterDefinitionCount { get; init; }

    public int MonsterSpawnCount { get; init; }

    public int MerchantCount { get; init; }

    public int NpcCount { get; init; }

    public int DynamicVariableCount { get; init; }

    public int StartPointCount { get; init; }

    public int AutoLoginConfigCount { get; init; }

    public int ShopItemCount { get; init; }

    public int ShopSaleItemCount { get; init; }

    public bool ScriptEnabled { get; init; }

    public long ScriptVersion { get; init; }
}
