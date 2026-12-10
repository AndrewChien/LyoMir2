using AdminContracts;
using System.Globalization;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminPlayerService
{
    private const int MaxKickReasonLength = 200;

    public GameServerAdminPlayerListDto GetPlayers(int take = 100, string nameFilter = null, string sort = null)
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return new GameServerAdminPlayerListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                TotalCount = 0,
                Items = Array.Empty<GameServerAdminPlayerListItemDto>()
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var matchedItems = engine.PlayObjects
            .Where(item => item != null)
            .Where(item => !item.m_boGhost)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.m_sCharName)
                    && item.m_sCharName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .Select(ToListItem)
            .ToArray();
        var items = SortPlayers(matchedItems, sort)
            .Take(Math.Clamp(take, 1, 500))
            .ToArray();

        return new GameServerAdminPlayerListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = matchedItems.Length,
            Items = items
        };
    }

    public GameServerAdminPlayerKickResultDto Kick(GameServerAdminPlayerKickRequestDto request)
    {
        if (M2Share.UserEngine == null)
        {
            return Failed(string.Empty, "UserEngine 未初始化，无法踢玩家下线。");
        }

        var characterName = NormalizeName(request?.CharacterName);
        if (string.IsNullOrWhiteSpace(characterName))
        {
            return Failed(characterName, "角色名不能为空。");
        }

        var reason = NormalizeReason(request?.Reason);
        if (reason.Length > MaxKickReasonLength)
        {
            return Failed(characterName, "踢下线原因不能超过 " + MaxKickReasonLength + " 个字符。");
        }

        var playObject = M2Share.UserEngine.GetPlayObject(characterName);
        if (playObject == null)
        {
            return Failed(characterName, "未找到当前在线玩家：" + characterName);
        }

        playObject.RecordKickOffline();
        playObject.m_boKickFlag = true;
        playObject.m_boEmergencyClose = true;

        return new GameServerAdminPlayerKickResultDto
        {
            Success = true,
            RequestedAtUtc = DateTimeOffset.UtcNow,
            CharacterName = playObject.m_sCharName ?? characterName,
            Account = playObject.m_sUserID ?? string.Empty,
            MapName = playObject.m_sMapName ?? string.Empty,
            X = playObject.m_nCurrX,
            Y = playObject.m_nCurrY,
            Reason = reason,
            Summary = "已请求踢玩家 " + (playObject.m_sCharName ?? characterName) + " 下线。"
        };
    }

    private static GameServerAdminPlayerKickResultDto Failed(string characterName, string summary)
    {
        return new GameServerAdminPlayerKickResultDto
        {
            Success = false,
            RequestedAtUtc = DateTimeOffset.UtcNow,
            CharacterName = characterName ?? string.Empty,
            Summary = summary,
            Reason = summary
        };
    }

    private static string NormalizeName(string value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string NormalizeReason(string value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    private static GameServerAdminPlayerListItemDto ToListItem(TPlayObject item)
    {
        var baseAbility = item.m_Abil ?? item.m_WAbil;
        var runtimeAbility = item.m_WAbil ?? item.m_Abil;
        var reLevel = item.m_btReLevel;
        var level = baseAbility?.Level ?? runtimeAbility?.Level ?? 0;
        var experience = baseAbility?.Exp ?? 0;
        var maxExperience = baseAbility?.MaxExp ?? 0;
        var hp = runtimeAbility?.HP ?? 0;
        var maxHp = runtimeAbility?.MaxHP ?? 0;
        var mp = runtimeAbility?.MP ?? 0;
        var maxMp = runtimeAbility?.MaxMP ?? 0;
        var dc = runtimeAbility?.DC ?? 0;
        var mc = runtimeAbility?.MC ?? 0;
        var sc = runtimeAbility?.SC ?? 0;

        return new GameServerAdminPlayerListItemDto
        {
            CharacterName = item.m_sCharName ?? string.Empty,
            Account = item.m_sUserID ?? string.Empty,
            MapName = item.m_sMapName ?? string.Empty,
            X = item.m_nCurrX,
            Y = item.m_nCurrY,
            Level = level,
            ReLevel = reLevel,
            Job = item.m_btJob,
            JobName = FormatJobName(item.m_btJob),
            Experience = experience,
            MaxExperience = maxExperience,
            Gold = item.m_nGold,
            GameGold = item.m_nGameGold,
            GamePoint = item.m_nGamePoint,
            PkPoint = item.m_nPkPoint,
            Hp = hp,
            MaxHp = maxHp,
            Mp = mp,
            MaxMp = maxMp,
            AttackMin = HUtil32.LoWord(dc),
            AttackMax = HUtil32.HiWord(dc),
            MagicMin = HUtil32.LoWord(mc),
            MagicMax = HUtil32.HiWord(mc),
            TaoMin = HUtil32.LoWord(sc),
            TaoMax = HUtil32.HiWord(sc),
            CombatScore = BuildCombatScore(runtimeAbility, reLevel),
            Permission = item.m_btPermission,
            IpAddress = item.m_sIPaddr ?? string.Empty,
            IsAdminMode = item.m_boAdminMode,
            IsGhost = item.m_boGhost,
            IsDeath = item.m_boDeath
        };
    }

    private static IOrderedEnumerable<GameServerAdminPlayerListItemDto> SortPlayers(
        IEnumerable<GameServerAdminPlayerListItemDto> items,
        string sort)
    {
        return NormalizeSort(sort) switch
        {
            "Combat" => items
                .OrderByDescending(static item => item.CombatScore)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "Level" => items
                .OrderByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenByDescending(static item => item.Experience)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "Experience" => items
                .OrderByDescending(static item => item.Experience)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "Gold" => items
                .OrderByDescending(static item => item.Gold)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "GameGold" => items
                .OrderByDescending(static item => item.GameGold)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "GamePoint" => items
                .OrderByDescending(static item => item.GamePoint)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            "PkPoint" => items
                .OrderByDescending(static item => item.PkPoint)
                .ThenByDescending(static item => item.ReLevel)
                .ThenByDescending(static item => item.Level)
                .ThenBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase),
            _ => items.OrderBy(static item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static string NormalizeSort(string value)
    {
        return (value ?? string.Empty).Trim() switch
        {
            "Combat" => "Combat",
            "Level" => "Level",
            "Experience" => "Experience",
            "Gold" => "Gold",
            "GameGold" => "GameGold",
            "GamePoint" => "GamePoint",
            "PkPoint" => "PkPoint",
            _ => "Name"
        };
    }

    private static long BuildCombatScore(TAbility ability, int reLevel)
    {
        if (ability == null)
        {
            return 0;
        }

        var attack = HUtil32.LoWord(ability.DC) + HUtil32.HiWord(ability.DC);
        var magic = HUtil32.LoWord(ability.MC) + HUtil32.HiWord(ability.MC);
        var tao = HUtil32.LoWord(ability.SC) + HUtil32.HiWord(ability.SC);
        var defense = HUtil32.LoWord(ability.AC) + HUtil32.HiWord(ability.AC)
            + HUtil32.LoWord(ability.MAC) + HUtil32.HiWord(ability.MAC);
        return reLevel * 10_000_000L
            + ability.Level * 100_000L
            + ability.MaxHP * 5L
            + ability.MaxMP * 3L
            + (attack + magic + tao) * 1_000L
            + defense * 500L;
    }

    private static string FormatJobName(int job)
    {
        return job switch
        {
            M2Share.jWarr => "战士",
            M2Share.jWizard => "法师",
            M2Share.jTaos => "道士",
            _ => "职业 " + job.ToString(CultureInfo.InvariantCulture)
        };
    }
}
