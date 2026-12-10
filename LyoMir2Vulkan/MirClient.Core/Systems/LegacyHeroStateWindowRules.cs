using System.Globalization;
using MirClient.Core.Util;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyHeroStateWindowRules
{
    public const int WindowImageIndex = 808;
    public const int WindowRightInset = LegacyStateWindowRules.DefaultWidth * 2;
    public const int DefaultWidth = LegacyStateWindowRules.DefaultWidth;
    public const int DefaultHeight = LegacyStateWindowRules.DefaultHeight;

    public const int CloseImageIndex = LegacyStateWindowRules.CloseImageIndex;
    public const int CloseLeft = LegacyStateWindowRules.CloseLeft;
    public const int CloseTop = LegacyStateWindowRules.CloseTop;

    public const int TabImageIndex = LegacyStateWindowRules.TabImageIndex;
    public const int TabLeft = LegacyStateWindowRules.TabLeft;
    public const int TabTop = LegacyStateWindowRules.TabTop;
    public const int TabCount = LegacyStateWindowRules.TabCount;

    public const int BaseInnerPowerToggleImageIndex = 746;
    public const int InnerPowerToggleLeft = 36;
    public const int InnerPowerToggleTop = 31;

    public const int PaperDollMaleImageIndex = 380;
    public const int PaperDollFemaleImageIndex = 381;
    public const int PaperDollLeft = 38;
    public const int PaperDollTop = 52;
    public const int PaperDollOverlayLeft = 31;
    public const int PaperDollOverlayTop = 96;
    public const int HeroNameCenterX = 122;
    public const int HeroNameY = 53;

    public const int AbilityTextLeft = 110;
    public const int AbilityTextTop = 98;

    public const int AttributeTextLeft = 58;
    public const int AttributeTextTop = 62;
    public const int AttributeValueOffsetX = 75;
    public const int AttributeLineHeight = 14;

    public static LegacyStateWindowRect GetInitialWindowRect(
        int screenWidth,
        int windowWidth = DefaultWidth,
        int windowHeight = DefaultHeight) =>
        new(Math.Max(0, screenWidth - (windowWidth * 2)), 0, windowWidth, windowHeight);

    public static LegacyStateWindowRect GetCloseRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + CloseLeft, windowTop + CloseTop, Math.Max(0, width), Math.Max(0, height));

    public static int GetTabImageIndex(LegacyStateWindowPage page) =>
        TabImageIndex + Math.Clamp((int)page, 0, TabCount - 1);

    public static LegacyStateWindowRect GetTabRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + TabLeft, windowTop + TabTop, Math.Max(0, width), Math.Max(0, height));

    public static bool TryGetPageFromWindowLocalPoint(
        int localX,
        int localY,
        out LegacyStateWindowPage page) =>
        LegacyStateWindowRules.TryGetPageFromWindowLocalPoint(localX, localY, out page);

    public static bool TryGetUseSlotRect(int windowLeft, int windowTop, int slotIndex, out LegacyStateWindowRect rect) =>
        LegacyStateWindowRules.TryGetUseSlotRect(windowLeft, windowTop, slotIndex, out rect);

    public static int GetPaperDollBackgroundImageIndex(int sex) =>
        sex == 1 ? PaperDollFemaleImageIndex : PaperDollMaleImageIndex;

    public static LegacyStateWindowRect GetPaperDollBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + PaperDollLeft, windowTop + PaperDollTop, Math.Max(0, width), Math.Max(0, height));

    public static (int X, int Y) GetPaperDollOverlayBasePoint(int windowLeft, int windowTop) =>
        (windowLeft + PaperDollOverlayLeft, windowTop + PaperDollOverlayTop);

    public static LegacyStateWindowRect GetInnerPowerToggleRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerToggleLeft, windowTop + InnerPowerToggleTop, Math.Max(0, width), Math.Max(0, height));

    public static int GetInnerPowerToggleImageIndex(bool innerPowerState) =>
        BaseInnerPowerToggleImageIndex + (innerPowerState ? 1 : 0);

    public static bool CanOpenClientHeroState(bool hasMyself, bool hasHeroObject, bool heroEnabled) =>
        hasMyself && hasHeroObject && heroEnabled;

    public static MirColor4 GetOverlayTextColor(bool heroDead) =>
        heroDead
            ? new MirColor4(0.75f, 0.75f, 0.75f, 1f)
            : new MirColor4(0.92f, 0.92f, 0.92f, 1f);

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildAbilityTextLines(
        Ability ability,
        int windowLeft,
        int windowTop,
        bool heroDead = false)
    {
        int x = windowLeft + AbilityTextLeft;
        int y = windowTop + AbilityTextTop;
        int textColor = heroDead ? LegacyStateWindowRules.ClSilver : LegacyStateWindowRules.ClWhite;
        return
        [
            CreatePlain(FormatRange(ability.AC), x, y + 0, textColor),
            CreatePlain(FormatRange(ability.MAC), x, y + 20, textColor),
            CreatePlain(FormatRange(ability.DC), x, y + 40, textColor),
            CreatePlain(FormatRange(ability.MC), x, y + 60, textColor),
            CreatePlain(FormatRange(ability.SC), x, y + 80, textColor),
            CreatePlain(ability.HP.ToString(CultureInfo.InvariantCulture) + "/" + ability.MaxHP.ToString(CultureInfo.InvariantCulture), x, y + 100, textColor),
            CreatePlain(ability.MP.ToString(CultureInfo.InvariantCulture) + "/" + ability.MaxMP.ToString(CultureInfo.InvariantCulture), x, y + 120, textColor)
        ];
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildAttributeTextLines(
        Ability ability,
        byte hitPoint,
        byte speedPoint,
        byte antiMagic,
        byte antiPoison,
        byte poisonRecover,
        byte healthRecover,
        byte spellRecover,
        int windowLeft,
        int windowTop,
        bool heroDead = false)
    {
        var lines = new List<LegacyStateWindowTextLine>(24);
        int labelX = windowLeft + AttributeTextLeft;
        int valueX = labelX + AttributeValueOffsetX;
        int y = windowTop + AttributeTextTop;
        int labelColor = heroDead ? LegacyStateWindowRules.ClSilver : LegacyStateWindowRules.ClWhite;
        int valueColor = heroDead ? LegacyStateWindowRules.ClSilver : LegacyStateWindowRules.ClSilver;

        AddPair("当前经验", ability.Exp.ToString(CultureInfo.InvariantCulture), 0);
        AddPair("升级经验", ability.MaxExp.ToString(CultureInfo.InvariantCulture), 1);
        AddPair("背包重量", ability.Weight.ToString(CultureInfo.InvariantCulture) + "/" + ability.MaxWeight.ToString(CultureInfo.InvariantCulture), 2, ability.Weight > ability.MaxWeight);
        AddPair("穿戴重量", ability.WearWeight.ToString(CultureInfo.InvariantCulture) + "/" + ability.MaxWearWeight.ToString(CultureInfo.InvariantCulture), 3, ability.WearWeight > ability.MaxWearWeight);
        AddPair("腕力", ability.HandWeight.ToString(CultureInfo.InvariantCulture) + "/" + ability.MaxHandWeight.ToString(CultureInfo.InvariantCulture), 4, ability.HandWeight > ability.MaxHandWeight);
        AddPair("准确度", hitPoint.ToString(CultureInfo.InvariantCulture), 5);
        AddPair("敏捷度", speedPoint.ToString(CultureInfo.InvariantCulture), 6);
        AddPair("魔法躲避", "+" + (antiMagic * 10).ToString(CultureInfo.InvariantCulture) + "%", 7);
        AddPair("毒物躲避", "+" + (antiPoison * 10).ToString(CultureInfo.InvariantCulture) + "%", 8);
        AddPair("中毒恢复", "+" + (poisonRecover * 10).ToString(CultureInfo.InvariantCulture) + "%", 9);
        AddPair("体力恢复", "+" + (healthRecover * 10).ToString(CultureInfo.InvariantCulture) + "%", 10);
        AddPair("魔法恢复", "+" + (spellRecover * 10).ToString(CultureInfo.InvariantCulture) + "%", 11);

        return lines;

        void AddPair(string label, string value, int row, bool valueRed = false)
        {
            int lineY = y + (AttributeLineHeight * row);
            lines.Add(CreatePlain(label, labelX, lineY, labelColor));
            lines.Add(CreatePlain(value, valueX, lineY, heroDead ? valueColor : (valueRed ? LegacyStateWindowRules.ClRed : LegacyStateWindowRules.ClSilver)));
        }
    }

    private static string FormatRange(int packed) =>
        (packed & 0xFFFF).ToString(CultureInfo.InvariantCulture) + "-" + ((packed >> 16) & 0xFFFF).ToString(CultureInfo.InvariantCulture);

    private static LegacyStateWindowTextLine CreatePlain(
        string text,
        int x,
        int y,
        int color = LegacyStateWindowRules.ClWhite) =>
        new(
            text,
            x,
            y,
            color,
            false,
            LegacyStateWindowRules.ClBlack,
            LegacyTextDrawMode.Plain,
            LegacyTextRenderingRules.DefaultFontSizeDip,
            false);
}
