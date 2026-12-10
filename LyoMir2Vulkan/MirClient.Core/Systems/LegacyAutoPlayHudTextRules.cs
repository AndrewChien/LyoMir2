using System.Globalization;

namespace MirClient.Core.Systems;

public enum LegacyAutoPlayHudTextKind
{
    PickupCurrentCell,
    PickupTarget,
    MonsterBasicAttack,
    MonsterMagicAttack,
    MonsterChase,
    RouteSearch,
    FixedPointSearch,
    RandomSearch,
    OverZoneReturn,
    OverZoneRandomSearch
}

public readonly record struct LegacyAutoPlayHudTextLine(
    LegacyAutoPlayHudTextKind Kind,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacyAutoPlayHudTextRules
{
    public const int X = 190;
    public const int Y = 5;
    public const int ForegroundTColor = LegacyTextRenderingRules.ClLime;
    public const int BackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode DrawMode = LegacyTextDrawMode.BoldOutline;

    public const string PickupCurrentCellText = "拾取物品";
    public const string RandomSearchText = "[挂机] 随机搜寻目标...";

    public static bool ShouldDraw(bool timerAutoPlayEnabled, string? text) =>
        timerAutoPlayEnabled && !string.IsNullOrWhiteSpace(text);

    public static bool TryBuildLine(
        bool timerAutoPlayEnabled,
        string? text,
        LegacyAutoPlayHudTextKind kind,
        out LegacyAutoPlayHudTextLine line)
    {
        if (!ShouldDraw(timerAutoPlayEnabled, text))
        {
            line = default;
            return false;
        }

        line = new(
            kind,
            text!.Trim(),
            X,
            Y,
            ForegroundTColor,
            BackgroundTColor,
            DrawMode);
        return true;
    }

    public static string BuildPickupTargetText(string? itemName, int x, int y) =>
        $"[挂机] 物品目标：{NormalizeName(itemName)}({Format(x)},{Format(y)}) 正在去拾取";

    public static string BuildMonsterBasicAttackText(string? monsterName, int x, int y) =>
        $"[挂机] 怪物目标：{NormalizeName(monsterName)} ({Format(x)},{Format(y)}) 正在使用普通攻击";

    public static string BuildMonsterMagicAttackText(string? monsterName, int x, int y) =>
        $"[挂机] 怪物目标：{NormalizeName(monsterName)} ({Format(x)},{Format(y)}) 正在使用魔法攻击";

    public static string BuildMonsterChaseText(string? monsterName, int x, int y) =>
        $"[挂机] 怪物目标：{NormalizeName(monsterName)} ({Format(x)},{Format(y)}) 正在跑向";

    public static string BuildRouteSearchText(int x, int y) =>
        $"[挂机] 循路搜寻目标({Format(x)},{Format(y)})";

    public static string BuildFixedPointSearchText(int x, int y) =>
        $"[挂机] 定点随机搜寻目标({Format(x)},{Format(y)})";

    public static string BuildOverZoneReturnText(int x, int y) =>
        $"[挂机] 超出搜寻范围,返回({Format(x)},{Format(y)})";

    public static string BuildOverZoneRandomSearchText(int x, int y) =>
        $"[挂机] 超出搜寻范围,随机搜寻目标({Format(x)},{Format(y)})";

    private static string Format(int value) =>
        value.ToString(CultureInfo.InvariantCulture);

    private static string NormalizeName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
}
