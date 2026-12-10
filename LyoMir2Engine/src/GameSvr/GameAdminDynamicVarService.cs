using AdminContracts;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminDynamicVarService
{
    public GameServerAdminDynamicVarListDto GetGlobalVariables(string nameFilter = null, int take = 200)
    {
        var vars = M2Share.g_DynamicVarList;
        if (vars == null)
        {
            return new GameServerAdminDynamicVarListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var items = vars.Values
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.sName)
                    && item.sName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(item.sString)
                    && item.sString.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.sName, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Clamp(take, 1, 1000))
            .Select(item => ToDto(item))
            .ToArray();

        return new GameServerAdminDynamicVarListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = items.Length,
            Items = items
        };
    }

    public GameServerAdminDynamicVarMutationResultDto UpsertGlobalVariable(string name, string value)
    {
        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。");
        }

        M2Share.g_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);

        M2Share.g_DynamicVarList[normalizedName] = new TDynamicVar
        {
            sName = normalizedName,
            VarType = VarType.String,
            sString = value ?? string.Empty,
            nInternet = 0
        };

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Global",
            Name = normalizedName,
            Value = value ?? string.Empty,
            Reason = string.Empty
        };
    }

    public GameServerAdminDynamicVarMutationResultDto DeleteGlobalVariable(string name)
    {
        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。");
        }

        if (M2Share.g_DynamicVarList == null || !M2Share.g_DynamicVarList.Remove(normalizedName))
        {
            return Fail("指定动态变量不存在。", normalizedName);
        }

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Global",
            Name = normalizedName,
            Value = string.Empty,
            Reason = string.Empty
        };
    }

    public GameServerAdminDynamicVarListDto GetMapVariables(string mapName, string nameFilter = null, int take = 200)
    {
        var map = ResolveMap(mapName);
        if (map == null)
        {
            return new GameServerAdminDynamicVarListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var items = (map.m_DynamicVarList ?? new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase)).Values
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.sName)
                    && item.sName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(item.sString)
                    && item.sString.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.sName, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Clamp(take, 1, 1000))
            .Select(item => ToDto(item, "Map:" + (map.sMapName ?? string.Empty)))
            .ToArray();

        return new GameServerAdminDynamicVarListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = items.Length,
            Items = items
        };
    }

    public GameServerAdminDynamicVarMutationResultDto UpsertMapVariable(string mapName, string name, string value)
    {
        var normalizedMapName = NormalizeName(mapName);
        if (string.IsNullOrWhiteSpace(normalizedMapName))
        {
            return Fail("地图名不能为空。", scope: "Map");
        }

        var map = ResolveMap(normalizedMapName);
        if (map == null)
        {
            return Fail("指定地图不存在。", scope: "Map", mapName: normalizedMapName);
        }

        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。", scope: "Map", mapName: normalizedMapName);
        }

        map.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        map.m_DynamicVarList[normalizedName] = new TDynamicVar
        {
            sName = normalizedName,
            VarType = VarType.String,
            sString = value ?? string.Empty,
            nInternet = 0
        };

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Map",
            MapName = normalizedMapName,
            Name = normalizedName,
            Value = value ?? string.Empty,
            Reason = string.Empty
        };
    }

    public GameServerAdminDynamicVarMutationResultDto DeleteMapVariable(string mapName, string name)
    {
        var normalizedMapName = NormalizeName(mapName);
        if (string.IsNullOrWhiteSpace(normalizedMapName))
        {
            return Fail("地图名不能为空。", scope: "Map");
        }

        var map = ResolveMap(normalizedMapName);
        if (map == null)
        {
            return Fail("指定地图不存在。", scope: "Map", mapName: normalizedMapName);
        }

        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。", scope: "Map", mapName: normalizedMapName);
        }

        if (map.m_DynamicVarList == null || !map.m_DynamicVarList.Remove(normalizedName))
        {
            return Fail("指定动态变量不存在。", normalizedName, "Map", normalizedMapName);
        }

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Map",
            MapName = normalizedMapName,
            Name = normalizedName,
            Value = string.Empty,
            Reason = string.Empty
        };
    }

    public GameServerAdminDynamicVarListDto GetPlayerVariables(string characterName, string nameFilter = null, int take = 200)
    {
        var player = ResolvePlayer(characterName);
        if (player == null)
        {
            return new GameServerAdminDynamicVarListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var items = (player.m_DynamicVarList ?? new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase)).Values
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.sName)
                    && item.sName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(item.sString)
                    && item.sString.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.sName, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Clamp(take, 1, 1000))
            .Select(item => ToDto(item, "Player:" + (player.m_sCharName ?? string.Empty)))
            .ToArray();

        return new GameServerAdminDynamicVarListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalCount = items.Length,
            Items = items
        };
    }

    public GameServerAdminDynamicVarMutationResultDto UpsertPlayerVariable(string characterName, string name, string value)
    {
        var normalizedCharacterName = NormalizeName(characterName);
        if (string.IsNullOrWhiteSpace(normalizedCharacterName))
        {
            return Fail("角色名不能为空。", scope: "Player");
        }

        var player = ResolvePlayer(normalizedCharacterName);
        if (player == null)
        {
            return Fail("指定在线角色不存在。", scope: "Player", mapName: normalizedCharacterName);
        }

        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。", scope: "Player", mapName: normalizedCharacterName);
        }

        player.m_DynamicVarList ??= new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_DynamicVarList[normalizedName] = new TDynamicVar
        {
            sName = normalizedName,
            VarType = VarType.String,
            sString = value ?? string.Empty,
            nInternet = 0
        };

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Player",
            MapName = normalizedCharacterName,
            Name = normalizedName,
            Value = value ?? string.Empty,
            Reason = string.Empty
        };
    }

    public GameServerAdminDynamicVarMutationResultDto DeletePlayerVariable(string characterName, string name)
    {
        var normalizedCharacterName = NormalizeName(characterName);
        if (string.IsNullOrWhiteSpace(normalizedCharacterName))
        {
            return Fail("角色名不能为空。", scope: "Player");
        }

        var player = ResolvePlayer(normalizedCharacterName);
        if (player == null)
        {
            return Fail("指定在线角色不存在。", scope: "Player", mapName: normalizedCharacterName);
        }

        var normalizedName = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return Fail("变量名不能为空。", scope: "Player", mapName: normalizedCharacterName);
        }

        if (player.m_DynamicVarList == null || !player.m_DynamicVarList.Remove(normalizedName))
        {
            return Fail("指定动态变量不存在。", normalizedName, "Player", normalizedCharacterName);
        }

        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = true,
            Scope = "Player",
            MapName = normalizedCharacterName,
            Name = normalizedName,
            Value = string.Empty,
            Reason = string.Empty
        };
    }

    private static GameServerAdminDynamicVarItemDto ToDto(TDynamicVar item, string scope = "Global")
    {
        var valueType = item.VarType.ToString();
        var stringValue = item.sString ?? string.Empty;
        var integerValue = item.nInternet;
        var effectiveValue = item.VarType == VarType.Integer ? integerValue.ToString() : stringValue;

        return new GameServerAdminDynamicVarItemDto
        {
            Scope = scope,
            Name = item.sName ?? string.Empty,
            ValueType = valueType,
            IntegerValue = integerValue,
            StringValue = stringValue,
            EffectiveValue = effectiveValue
        };
    }

    private static Envirnoment ResolveMap(string mapName)
    {
        return string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName.Trim());
    }

    private static TPlayObject ResolvePlayer(string characterName)
    {
        return string.IsNullOrWhiteSpace(characterName)
            ? null
            : M2Share.UserEngine?.PlayObjects?.FirstOrDefault(item =>
                item != null
                && !item.m_boGhost
                && string.Equals(item.m_sCharName, characterName.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeName(string name) => name?.Trim() ?? string.Empty;

    private static GameServerAdminDynamicVarMutationResultDto Fail(string reason, string name = "", string scope = "Global", string mapName = "")
    {
        return new GameServerAdminDynamicVarMutationResultDto
        {
            Success = false,
            Scope = scope,
            MapName = mapName ?? string.Empty,
            Name = name ?? string.Empty,
            Value = string.Empty,
            Reason = reason
        };
    }
}
