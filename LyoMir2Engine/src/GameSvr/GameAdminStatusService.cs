using AdminContracts;

namespace GameSvr;

public sealed class GameAdminStatusService
{
    public GameServerAdminStatusDto GetStatus()
    {
        return new GameServerAdminStatusDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            IsRunning = true,
            IsStartReady = M2Share.boStartReady,
            OnlinePlayerCount = M2Share.UserEngine?.OnlinePlayObject ?? 0,
            LoadedMapCount = M2Share.MapManager?.Maps?.Count ?? 0,
            LoadedMonsterCount = M2Share.UserEngine?.MonsterList?.Count ?? 0,
            LoadedMerchantCount = M2Share.UserEngine?.m_MerchantList?.Count ?? 0,
            LoadedNpcCount = M2Share.UserEngine?.QuestNPCList?.Count ?? 0,
            DatabaseProvider = string.IsNullOrWhiteSpace(M2Share.g_Config.sDBType) ? "Unknown" : M2Share.g_Config.sDBType,
            Version = typeof(GameApp).Assembly.GetName().Version?.ToString() ?? "unknown"
        };
    }
}
