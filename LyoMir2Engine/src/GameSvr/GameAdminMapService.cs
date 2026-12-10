using AdminContracts;

namespace GameSvr;

public sealed class GameAdminMapService
{
    public GameServerAdminMapListDto GetMaps(string nameFilter = null)
    {
        var maps = M2Share.MapManager?.Maps;
        if (maps == null)
        {
            return new GameServerAdminMapListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                TotalCount = 0,
                Items = Array.Empty<GameServerAdminMapListItemDto>()
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var items = maps
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.sMapName)
                    && item.sMapName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(item.sMapDesc)
                    && item.sMapDesc.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new GameServerAdminMapListItemDto
            {
                MapName = item.sMapName ?? string.Empty,
                MapDescription = item.sMapDesc ?? string.Empty,
                MapFileName = item.m_sMapFileName ?? string.Empty,
                Width = item.wWidth,
                Height = item.wHeight,
                ServerIndex = item.nServerIndex,
                HumanCount = item.HumCount,
                MonsterCount = item.MonCount,
                DynamicVariableCount = item.m_DynamicVarList?.Count ?? 0,
                IsSafeZone = item.Flag?.boSAFE ?? false,
                IsFightZone = item.Flag?.boFightZone ?? false,
                IsFight3Zone = item.Flag?.boFight3Zone ?? false,
                IsDarkness = item.Flag?.boDarkness ?? false,
                NoReconnect = item.Flag?.boNORECONNECT ?? false,
                NoReconnectMapName = item.Flag?.sNoReConnectMap ?? string.Empty
            })
            .OrderBy(item => item.MapName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new GameServerAdminMapListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = items.Length,
            Items = items
        };
    }
}
