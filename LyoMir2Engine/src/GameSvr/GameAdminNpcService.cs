using AdminContracts;

namespace GameSvr;

public sealed class GameAdminNpcService
{
    public GameServerAdminNpcListDto GetNpcs(string nameFilter = null)
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return new GameServerAdminNpcListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var items = new List<GameServerAdminNpcListItemDto>();

        foreach (var npc in engine.QuestNPCList ?? Array.Empty<NormNpc>())
        {
            if (npc == null || !MatchesFilter(npc.m_sCharName, npc.m_sMapName, normalizedFilter))
            {
                continue;
            }

            items.Add(new GameServerAdminNpcListItemDto
            {
                Kind = "Npc",
                CharacterName = npc.m_sCharName ?? string.Empty,
                MapName = npc.m_sMapName ?? string.Empty,
                X = npc.m_nCurrX,
                Y = npc.m_nCurrY,
                FilePath = npc.m_sFilePath ?? string.Empty,
                ScriptPath = string.Empty,
                ScriptName = string.Empty,
                Flag = npc.m_nFlag,
                IsHide = npc.m_boIsHide,
                IsFixedHideMode = npc.m_boFixedHideMode,
                IsGhost = npc.m_boGhost,
                IsMapQuestRuntime = npc.m_boMapQuestRuntime,
                IsCastle = false,
                CanMove = false,
                MoveTimeSeconds = 0,
                PriceRate = 0
            });
        }

        foreach (var merchant in engine.m_MerchantList?.OfType<Merchant>() ?? Enumerable.Empty<Merchant>())
        {
            if (merchant == null || !MatchesFilter(merchant.m_sCharName, merchant.m_sMapName, normalizedFilter))
            {
                continue;
            }

            items.Add(new GameServerAdminNpcListItemDto
            {
                Kind = "Merchant",
                CharacterName = merchant.m_sCharName ?? string.Empty,
                MapName = merchant.m_sMapName ?? string.Empty,
                X = merchant.m_nCurrX,
                Y = merchant.m_nCurrY,
                FilePath = merchant.m_sFilePath ?? string.Empty,
                ScriptPath = ResolveMerchantScriptPath(merchant),
                ScriptName = merchant.m_sScript ?? string.Empty,
                Flag = merchant.m_nFlag,
                IsHide = merchant.m_boIsHide,
                IsFixedHideMode = merchant.m_boFixedHideMode,
                IsGhost = merchant.m_boGhost,
                IsMapQuestRuntime = merchant.m_boMapQuestRuntime,
                IsCastle = merchant.m_boCastle,
                CanMove = merchant.m_boCanMove,
                MoveTimeSeconds = merchant.m_dwMoveTime,
                PriceRate = merchant.m_nPriceRate
            });
        }

        var ordered = items
            .OrderBy(item => item.Kind, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.MapName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new GameServerAdminNpcListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = ordered.Length,
            MerchantCount = ordered.Count(item => string.Equals(item.Kind, "Merchant", StringComparison.OrdinalIgnoreCase)),
            NpcCount = ordered.Count(item => string.Equals(item.Kind, "Npc", StringComparison.OrdinalIgnoreCase)),
            Items = ordered
        };
    }

    private static bool MatchesFilter(string characterName, string mapName, string normalizedFilter)
    {
        return string.IsNullOrWhiteSpace(normalizedFilter)
            || (!string.IsNullOrWhiteSpace(characterName)
                && characterName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(mapName)
                && mapName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase));
    }

    private static string ResolveMerchantScriptPath(Merchant merchant)
    {
        if (merchant == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(merchant.m_sFilePath)
            && !string.Equals(merchant.m_sFilePath, M2Share.sMarket_Def, StringComparison.OrdinalIgnoreCase))
        {
            return merchant.m_sFilePath.Trim('\\', '/') + "/" + (merchant.m_sCharName ?? string.Empty);
        }

        return M2Share.sMarket_Def + "/" + (merchant.m_sScript ?? string.Empty) + "-" + (merchant.m_sMapName ?? string.Empty);
    }
}
