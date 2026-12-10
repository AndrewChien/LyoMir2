using AdminContracts;

namespace GameSvr;

public sealed class GameAdminGlobalValueService
{
    private static readonly string[] SupportedGroups = { "GlobalVal", "GlobaDyMval", "GlobalAVal" };

    public GameServerAdminGlobalValueListDto GetValues(string group, int take = 200, int? index = null)
    {
        var normalizedGroup = NormalizeGroup(group);
        if (normalizedGroup == null || M2Share.g_Config == null)
        {
            return new GameServerAdminGlobalValueListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Group = group ?? string.Empty
            };
        }

        var items = normalizedGroup switch
        {
            "GlobalVal" => EnumerateIntArray(normalizedGroup, M2Share.g_Config.GlobalVal, take, index),
            "GlobaDyMval" => EnumerateIntArray(normalizedGroup, M2Share.g_Config.GlobaDyMval, take, index),
            "GlobalAVal" => EnumerateStringArray(normalizedGroup, M2Share.g_Config.GlobalAVal, take, index),
            _ => new List<GameServerAdminGlobalValueItemDto>()
        };

        return new GameServerAdminGlobalValueListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Group = normalizedGroup,
            TotalCount = items.Count,
            Items = items
        };
    }

    public GameServerAdminGlobalValueMutationResultDto UpsertValue(string group, int index, string value)
    {
        var normalizedGroup = NormalizeGroup(group);
        if (normalizedGroup == null)
        {
            return Fail("不支持的全局值分组。", group, index);
        }

        if (M2Share.g_Config == null)
        {
            return Fail("运行配置尚未初始化。", normalizedGroup, index);
        }

        if (!IsValidIndex(index))
        {
            return Fail("索引超出范围，允许 0-499。", normalizedGroup, index);
        }

        switch (normalizedGroup)
        {
            case "GlobalVal":
                if (!int.TryParse(value, out var globalVal))
                {
                    return Fail("GlobalVal 仅允许整数。", normalizedGroup, index);
                }

                M2Share.g_Config.GlobalVal[index] = globalVal;
                M2Share.SaveGlobalConfig();
                break;
            case "GlobaDyMval":
                if (!int.TryParse(value, out var dynamicVal))
                {
                    return Fail("GlobaDyMval 仅允许整数。", normalizedGroup, index);
                }

                M2Share.g_Config.GlobaDyMval[index] = dynamicVal;
                break;
            case "GlobalAVal":
                M2Share.g_Config.GlobalAVal[index] = value ?? string.Empty;
                M2Share.SaveGlobalConfig();
                break;
        }

        return new GameServerAdminGlobalValueMutationResultDto
        {
            Success = true,
            Group = normalizedGroup,
            Index = index,
            Value = value ?? string.Empty,
            Reason = string.Empty
        };
    }

    private static List<GameServerAdminGlobalValueItemDto> EnumerateIntArray(string group, int[] values, int take, int? index)
    {
        if (values == null)
        {
            return new List<GameServerAdminGlobalValueItemDto>();
        }

        return Enumerable.Range(0, values.Length)
            .Where(item => !index.HasValue || item == index.Value)
            .Take(Math.Clamp(take, 1, 1000))
            .Select(item => new GameServerAdminGlobalValueItemDto
            {
                Group = group,
                Index = item,
                ValueType = "Integer",
                IntegerValue = values[item],
                StringValue = string.Empty,
                EffectiveValue = values[item].ToString()
            })
            .ToList();
    }

    private static List<GameServerAdminGlobalValueItemDto> EnumerateStringArray(string group, string[] values, int take, int? index)
    {
        if (values == null)
        {
            return new List<GameServerAdminGlobalValueItemDto>();
        }

        return Enumerable.Range(0, values.Length)
            .Where(item => !index.HasValue || item == index.Value)
            .Take(Math.Clamp(take, 1, 1000))
            .Select(item => new GameServerAdminGlobalValueItemDto
            {
                Group = group,
                Index = item,
                ValueType = "String",
                IntegerValue = 0,
                StringValue = values[item] ?? string.Empty,
                EffectiveValue = values[item] ?? string.Empty
            })
            .ToList();
    }

    private static string NormalizeGroup(string group)
    {
        return SupportedGroups.FirstOrDefault(item => string.Equals(item, group?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsValidIndex(int index) => index >= 0 && index < 500;

    private static GameServerAdminGlobalValueMutationResultDto Fail(string reason, string group, int index)
    {
        return new GameServerAdminGlobalValueMutationResultDto
        {
            Success = false,
            Group = group ?? string.Empty,
            Index = index,
            Value = string.Empty,
            Reason = reason
        };
    }
}
