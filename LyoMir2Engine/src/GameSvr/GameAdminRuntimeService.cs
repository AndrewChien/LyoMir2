using AdminContracts;

namespace GameSvr;

public sealed class GameAdminRuntimeService
{
    public GameServerAdminRuntimeSummaryDto GetSummary()
    {
        var userEngine = M2Share.UserEngine;
        var scriptManager = M2Share.CSharpScriptManager;

        return new GameServerAdminRuntimeSummaryDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            OnlinePlayerCount = userEngine?.OnlinePlayObject ?? 0,
            TotalPlayerCount = userEngine?.PlayObjectCount ?? 0,
            LoadedPlayerCount = userEngine?.LoadPlayCount ?? 0,
            AiPlayerCount = userEngine?.AIPlayObjectCount ?? 0,
            AiQueueCount = userEngine?.AILogonQueueCount ?? 0,
            MapCount = M2Share.MapManager?.Maps?.Count ?? 0,
            MonsterDefinitionCount = userEngine?.MonsterList?.Count ?? 0,
            MonsterSpawnCount = userEngine?.m_MonGenList?.Count ?? 0,
            MerchantCount = userEngine?.m_MerchantList?.Count ?? 0,
            NpcCount = userEngine?.QuestNPCList?.Count ?? 0,
            DynamicVariableCount = M2Share.g_DynamicVarList?.Count ?? 0,
            StartPointCount = M2Share.StartPointList?.Count ?? 0,
            AutoLoginConfigCount = M2Share.g_AutoLoginList?.Count ?? 0,
            ShopItemCount = M2Share.g_GameShopItemList?.Count ?? 0,
            ShopSaleItemCount = M2Share.g_GameShopSaleItemList?.Count ?? 0,
            ScriptEnabled = scriptManager?.Enabled ?? false,
            ScriptVersion = scriptManager?.Version ?? 0
        };
    }
}
