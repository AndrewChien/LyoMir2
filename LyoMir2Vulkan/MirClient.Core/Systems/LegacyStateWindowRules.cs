using System.Globalization;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyStateWindowPage
{
    Equip = 0,
    Ability = 1,
    Attribute = 2,
    Magic = 3
}

public readonly record struct LegacyStateWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;

    public bool Contains(int x, int y) =>
        x >= Left &&
        x < RightExclusive &&
        y >= Top &&
        y < BottomExclusive;
}

public readonly record struct LegacyStateWindowTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundValue,
    bool ForegroundIsPaletteIndex,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode,
    int FontSizeDip,
    bool FontBold);

public readonly record struct LegacyStateMagicRowLayout(
    LegacyStateWindowRect IconRect,
    int KeyIconX,
    int KeyIconY,
    int LevelIconX,
    int LevelIconY,
    int ExpIconX,
    int ExpIconY,
    int NameX,
    int NameY,
    int LevelTextX,
    int LevelTextY,
    int TrainTextX,
    int TrainTextY,
    LegacyStateWindowRect HoverRect);

public readonly record struct LegacyStateVenationPointLayout(
    LegacyStateWindowRect PointRect,
    LegacyStateWindowRect LabelRect,
    string Label,
    string Hint,
    int RequiredInnerPowerLevel,
    int NeedleCount);

public readonly record struct LegacyStateSeriesSkillRowLayout(
    LegacyStateWindowRect ButtonRect,
    int IconX,
    int IconY,
    int LevelIconX,
    int LevelIconY,
    int ExpIconX,
    int ExpIconY,
    int NameX,
    int NameY,
    int LevelTextX,
    int LevelTextY,
    int TrainTextX,
    int TrainTextY,
    LegacyStateWindowRect HoverRect);

public static class LegacyStateWindowRules
{
    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClWhite = LegacyTextRenderingRules.ClWhite;
    public const int ClSilver = LegacyTextRenderingRules.ClSilver;
    public const int ClRed = LegacyTextRenderingRules.ClRed;
    public const int ClYellow = 0x00FFFF;

    public const int WindowImageIndex = 800;
    public const int AbilityPageWindowImageIndex = 806;
    public const int WindowRightInset = 232;
    public const int DefaultWidth = 232;
    public const int DefaultHeight = 362;

    public const int CloseImageIndex = 371;
    public const int CloseLeft = 8;
    public const int CloseTop = 39;

    public const int TabImageIndex = 802;
    public const int TabLeft = 3;
    public const int TabTop = 62;
    public const int TabCount = 4;
    public const int TabStepY = 47;
    public const int TabTextLeft = 6;
    public const int TabTextTop = 12;
    public const int TabTextLineHeight = LegacyTextRenderingRules.TextHeightAPlainHeight + 1;
    public const int TabActiveColorIndex = 103;
    public const int TabInactiveColorIndex = 92;
    public const int TabFontSizeDip = 13;

    public const int TabHitLeftInclusive = 5;
    public const int TabHitRightInclusive = 27;
    public const int TabHitEquipTopInclusive = 70;
    public const int TabHitEquipBottomInclusive = 102;
    public const int TabHitAbilityTopInclusive = 116;
    public const int TabHitAbilityBottomInclusive = 152;
    public const int TabHitAttributeTopInclusive = 162;
    public const int TabHitAttributeBottomInclusive = 198;
    public const int TabHitMagicTopInclusive = 208;
    public const int TabHitMagicBottomInclusive = 244;

    public const int PaperDollMaleImageIndex = 29;
    public const int PaperDollFemaleImageIndex = 30;
    public const int PaperDollLeft = 38;
    public const int PaperDollTop = 50;
    public const int HumAttributeTextLeft = 170;
    public const int HumAttributeTextTop = 52;
    public const int HumAttributeTextFontSizeDip = 24;
    public const string HumAttributeTextLegacyFontName = "隶书";
    public const int HeroMovingIndexOffset = 5000;
    public const bool UseSlotRightClickEnabled = false;
    public const bool StandaloneUseItemPanelFallbackEnabled = false;

    public const int AttributeBackgroundImageIndex = 32;
    public const int AttributeBackgroundLeft = 38;
    public const int AttributeBackgroundTop = 50;
    public const int AttributeTextLeft = AttributeBackgroundLeft + 20;
    public const int AttributeTextTop = AttributeBackgroundTop + 10;
    public const int AttributeValueOffsetX = 75;
    public const int AttributeLineHeight = 14;

    public const int AbilityTextLeft = 110;
    public const int AbilityTextTop = 96;

    public const int MagicListBackgroundImageIndex = 743;
    public const int MagicListLeft = 38;
    public const int MagicListTop = 50;
    public const int MagicPageSize = 6;
    public const int MagicLineHeight = 37;
    public const int MagicIconLeft = 46;
    public const int MagicIconWidth = 31;
    public const int MagicIconHeight = 33;
    public const int MagicTextLeftOffset = 48;
    public const int MagicTextTopOffset = 8;
    public const int MagicLevelTextYOffset = 15;
    public const int MagicKeyIconLeftOffset = 145;
    public const int MagicPageNumberLeftOffset = 210;
    public const int MagicPageNumberTopOffset = 273;
    public const int MagicPageNumberColorIndex = 93;
    public const int MagicLevelImageIndex = 112;
    public const int MagicExpImageIndex = 111;
    public const int MagicPageUpImageIndex = 398;
    public const int MagicPageDownImageIndex = 396;
    public const int MagicPageUpLeft = 213;
    public const int MagicPageUpTop = 113;
    public const int MagicPageDownLeft = 213;
    public const int MagicPageDownTop = 143;

    public const int InnerPowerToggleImageIndex = 744;
    public const int InnerPowerToggleLeft = 41;
    public const int InnerPowerToggleTop = 30;
    public const int InnerPowerToggleBasicLeftInclusive = 27;
    public const int InnerPowerToggleBasicRightInclusive = 82;
    public const int InnerPowerToggleInnerLeftInclusive = 94;
    public const int InnerPowerToggleInnerRightInclusive = 148;

    public const int InnerPowerInfoBackgroundImageIndex = 741;
    public const int InnerPowerInfoRowImageIndex = 752;
    public const int InnerPowerInfoLeft = 38;
    public const int InnerPowerInfoTop = 50;
    public const int InnerPowerInfoRowLeftOffset = 87;
    public const int InnerPowerInfoRowTopOffset = 50;
    public const int InnerPowerInfoRowHeight = 27;
    public const int InnerPowerInfoRowCount = 7;
    public const int InnerPowerInfoTextLeft = 48;
    public const int InnerPowerInfoTextTop = 105;
    public const int InnerPowerInfoValueOffsetX = 83;
    public const int InnerPowerInfoValueOffsetY = -1;
    public const int MaxInnerPowerLevel = 255;
    public const int InnerPowerVenationLeft = 38;
    public const int InnerPowerVenationTop = 50;
    public const int InnerPowerVenationFirstBackgroundImageIndex = 821;
    public const int InnerPowerVenationOtherBackgroundImageIndex = 820;
    public const int InnerPowerVenationTitleImageIndex = 830;
    public const int InnerPowerVenationOverlayImageIndex = 840;
    public const int InnerPowerVenationPointImageIndex = 850;
    public const int InnerPowerVenationPointOpenedImageIndex = 851;
    public const int InnerPowerVenationPointFlashBaseImageIndex = 852;
    public const int InnerPowerVenationPointFlashDefaultImageIndex = 853;
    public const int InnerPowerVenationBlendImageIndex = 860;
    public const int InnerPowerVenationButtonImageIndex = 812;
    public const int InnerPowerVenationButtonInactiveImageIndex = 813;
    public const int InnerPowerVenationTrainButtonImageIndex = 814;
    public const int InnerPowerVenationTitleLeftOffset = 96;
    public const int InnerPowerVenationTitleTopOffset = 5;
    public const int InnerPowerVenationLevelTextLeftOffset = 122;
    public const int InnerPowerVenationLevelTextTopOffset = 143;
    public const int InnerPowerVenationButtonLeft = 174;
    public const int InnerPowerVenationButtonTop = 70;
    public const int InnerPowerVenationButtonStepY = 23;
    public const int InnerPowerVenationButtonDefaultWidth = 31;
    public const int InnerPowerVenationButtonDefaultHeight = 17;
    public const int InnerPowerVenationButtonTextOffsetX = 4;
    public const int InnerPowerVenationButtonTextOffsetY = 3;
    public const int InnerPowerVenationTrainButtonLeft = 42;
    public const int InnerPowerVenationTrainButtonTop = 259;
    public const int InnerPowerVenationTrainButtonDefaultWidth = 56;
    public const int InnerPowerVenationTrainButtonDefaultHeight = 17;
    public const int InnerPowerVenationTrainButtonTextOffsetX = 5;
    public const int InnerPowerVenationTrainButtonTextOffsetY = 3;
    public const int InnerPowerVenationPointDefaultWidth = 23;
    public const int InnerPowerVenationPointDefaultHeight = 23;
    public const int InnerPowerVenationPointLabelFirstWidth = 28;
    public const int InnerPowerVenationPointLabelOtherWidth = 24;
    public const int InnerPowerVenationPointLabelHeight = 12;
    public const int InnerPowerVenationLevelColorIndex = 93;
    public const int InnerPowerVenationButtonActiveColorIndex = 93;
    public const int InnerPowerVenationButtonInactiveColorIndex = 92;
    public const int InnerPowerVenationButtonHoverColorIndex = 95;
    public const int InnerPowerVenationButtonDownColorIndex = 94;
    public const int InnerPowerVenationCount = 4;
    public const int InnerPowerVenationPointCount = 5;
    public const int InnerPowerVenationMaxLevel = 6;
    public const int InnerPowerSeriesBackgroundImageIndex = 900;
    public const int InnerPowerSeriesActionButtonImageIndex = 901;
    public const int InnerPowerSeriesSlotImageIndex = 903;
    public const int InnerPowerSeriesRandomSlotImageIndex = 909;
    public const int InnerPowerSeriesListBoxImageIndex = 911;
    public const int InnerPowerSeriesDisabledSlotImageIndex = 913;
    public const int InnerPowerSeriesSpecialSlotWuiImageIndex = 1297;
    public const int InnerPowerSeriesLeft = 38;
    public const int InnerPowerSeriesTop = 50;
    public const int InnerPowerSeriesRandomButtonLeft = 82;
    public const int InnerPowerSeriesRandomButtonTop = 97;
    public const int InnerPowerSeriesKeyButtonLeft = 140;
    public const int InnerPowerSeriesKeyButtonTop = 97;
    public const int InnerPowerSeriesSlotLeft = 56;
    public const int InnerPowerSeriesSlotTop = 60;
    public const int InnerPowerSeriesSlotStepX = 34;
    public const int InnerPowerSeriesSlotDefaultSize = 17;
    public const int InnerPowerSeriesRowStartOffset = 2;
    public const int InnerPowerSeriesRowNameTopOffset = 15;
    public const int InnerPowerSeriesRowLevelTopOffset = 30;
    public const int InnerPowerSeriesRowIconOffsetX = -1;
    public const int InnerPowerSeriesRowIconOffsetY = 7;
    public const int InnerPowerSeriesListTextLeftOffset = 5;
    public const int InnerPowerSeriesListTextTopOffset = 4;
    public const int InnerPowerSeriesListLineHeight = 16;
    public const int InnerPowerSeriesMaxSlots = 4;
    public const int InnerPowerSeriesMinMagicId = 100;
    public const int InnerPowerSeriesMaxMagicId = 111;
    public const int InnerPowerSeriesKeyConfigSettingsPage = LegacySettingsHotkeyPageRules.PageIndex;
    public const string InnerPowerSeriesKeyConfigHint = "设置施展连击的快捷键";

    private static readonly string[] TabLabels =
    [
        "装备",
        "状态",
        "属性",
        "技能"
    ];

    private static readonly string[] InnerPowerTabLabels =
    [
        "状态",
        "技能",
        "经络",
        "连击"
    ];

    private static readonly string[] HumAttributeLabels =
    [
        "",
        "金",
        "木",
        "水",
        "火",
        "土"
    ];

    private static readonly int[] HumAttributeColorIndexes =
    [
        0,
        149,
        221,
        147,
        57,
        45
    ];

    private static readonly string[] InnerPowerInfoLabels =
    [
        "当前内功等级",
        "当前内功经验",
        "升级所需经验",
        "内   力   值",
        "内功恢复速度",
        "内功增加伤害",
        "内功减免伤害"
    ];

    private static readonly string[] InnerPowerVenationLevelLabels =
    [
        "经络未通",
        "经络已通",
        "一重经络",
        "二重经络",
        "三重经络",
        "四重经络",
        "五重经络"
    ];

    private static readonly string[] InnerPowerVenationLevelNames =
    [
        "",
        "一",
        "二",
        "三",
        "四",
        "五"
    ];

    private static readonly string[] InnerPowerVenationNames =
    [
        "冲脉",
        "阴跷",
        "阴维",
        "任脉"
    ];

    private static readonly string[,] InnerPowerVenationPointNames =
    {
        { "幽门", "通谷", "商曲", "四满", "横骨" },
        { "睛明", "盘缺", "交信", "照海", "然谷" },
        { "廉泉", "期门", "府舍", "冲门", "筑宾" },
        { "承浆", "天突", "鸠尾", "气海", "曲骨" }
    };

    private static readonly string[,] InnerPowerVenationPointHints =
    {
        { "获得防御上限+3", "获得魔防上限+3", "获得防御下限+3", "获得魔防下限+3", "获得防御上限+2" },
        { "获得魔防上限+2", "获得防御下限+2", "获得魔防下限+2", "获得防御上限+1", "获得魔防上限+1" },
        { "获得防御下限+1", "获得魔防下限+1", "", "", "" },
        { "", "", "", "", "" }
    };

    private static readonly string[,] InnerPowerVenationJobSeriesSkills =
    {
        { "三绝杀", "追心刺", "断岳斩", "横扫千军" },
        { "双龙破", "凤舞祭", "惊雷爆", "冰天雪地" },
        { "虎啸诀", "八卦掌", "三焰咒", "万剑归宗" }
    };

    private static readonly int[,] InnerPowerVenationNeedLevels =
    {
        { 5, 7, 10, 13, 15 },
        { 19, 23, 25, 27, 33 },
        { 36, 39, 45, 48, 52 },
        { 56, 62, 72, 81, 95 }
    };

    private static readonly int[,] InnerPowerVenationNeedleCounts =
    {
        { 5, 3, 2, 2, 2 },
        { 6, 4, 3, 3, 3 },
        { 7, 5, 4, 4, 4 },
        { 8, 6, 5, 5, 5 }
    };

    private static readonly int[] InnerPowerSeriesLevelDamageExRates =
    [
        0, 5, 10, 20, 30, 50, 50, 50,
        50, 50, 50, 50, 50, 50, 50, 50
    ];

    private static readonly int[] InnerPowerSeriesPositionDamageExRates =
    [
        10, 15, 25, 30
    ];

    private static readonly int[,] InnerPowerVenationPointLefts =
    {
        { 73, 73, 75, 83, 88 },
        { 86, 85, 92, 99, 102 },
        { 84, 78, 77, 73, 70 },
        { 86, 86, 86, 86, 86 }
    };

    private static readonly int[,] InnerPowerVenationPointTops =
    {
        { 80, 108, 133, 155, 137 },
        { 74, 113, 153, 192, 233 },
        { 86, 117, 155, 188, 224 },
        { 70, 89, 110, 134, 158 }
    };

    private static readonly int[,] InnerPowerVenationPointLabelLefts =
    {
        { 120, 117, 41, 46, 126 },
        { 44, 43, 130, 62, 68 },
        { 42, 124, 41, 112, 107 },
        { 42, 132, 42, 132, 42 }
    };

    private static readonly int[,] InnerPowerVenationPointLabelTops =
    {
        { 85, 115, 138, 162, 143 },
        { 79, 118, 160, 198, 238 },
        { 91, 123, 160, 194, 229 },
        { 74, 95, 116, 141, 164 }
    };

    private static readonly int[] MagicIconTops =
    [
        57,
        94,
        132,
        169,
        206,
        243
    ];

    public static LegacyStateWindowRect GetInitialWindowRect(
        int screenWidth,
        int width = DefaultWidth,
        int height = DefaultHeight) =>
        new(Math.Max(0, Math.Max(0, screenWidth) - WindowRightInset), 0, Math.Max(0, width), Math.Max(0, height));

    public static int GetWindowImageIndex(LegacyStateWindowPage page, bool innerPowerState) =>
        !innerPowerState && page == LegacyStateWindowPage.Ability ? AbilityPageWindowImageIndex : WindowImageIndex;

    public static int GetTabImageIndex(LegacyStateWindowPage page) =>
        TabImageIndex + Math.Clamp((int)page, 0, TabCount - 1);

    public static int GetInnerPowerTabImageIndex(int innerPowerPage) =>
        TabImageIndex + Math.Clamp(innerPowerPage, 0, TabCount - 1);

    public static LegacyStateWindowRect GetCloseRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + CloseLeft, windowTop + CloseTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetTabRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + TabLeft, windowTop + TabTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetAttributeBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + AttributeBackgroundLeft, windowTop + AttributeBackgroundTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetMagicListBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + MagicListLeft, windowTop + MagicListTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetMagicPageUpRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + MagicPageUpLeft, windowTop + MagicPageUpTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetMagicPageDownRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + MagicPageDownLeft, windowTop + MagicPageDownTop, Math.Max(0, width), Math.Max(0, height));

    public static int GetInnerPowerToggleImageIndex(bool innerPowerState) =>
        InnerPowerToggleImageIndex + (innerPowerState ? 1 : 0);

    public static LegacyStateWindowRect GetInnerPowerToggleRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerToggleLeft, windowTop + InnerPowerToggleTop, Math.Max(0, width), Math.Max(0, height));

    public static bool TryGetInnerPowerStateFromToggleLocalPoint(int localX, out bool innerPowerState)
    {
        if (localX >= InnerPowerToggleBasicLeftInclusive && localX <= InnerPowerToggleBasicRightInclusive)
        {
            innerPowerState = false;
            return true;
        }

        if (localX >= InnerPowerToggleInnerLeftInclusive && localX <= InnerPowerToggleInnerRightInclusive)
        {
            innerPowerState = true;
            return true;
        }

        innerPowerState = default;
        return false;
    }

    public static LegacyStateWindowRect GetInnerPowerInfoBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerInfoLeft, windowTop + InnerPowerInfoTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerInfoRowRect(int windowLeft, int windowTop, int rowIndex, int width, int height) =>
        new(
            windowLeft + InnerPowerInfoLeft + InnerPowerInfoRowLeftOffset,
            windowTop + InnerPowerInfoTop + InnerPowerInfoRowTopOffset + (Math.Clamp(rowIndex, 0, InnerPowerInfoRowCount - 1) * InnerPowerInfoRowHeight),
            Math.Max(0, width),
            Math.Max(0, height));

    public static int GetInnerPowerVenationBackgroundImageIndex(int sex, int venationIndex)
    {
        int normalizedSex = sex == 1 ? 1 : 0;
        int venation = NormalizeVenationIndex(venationIndex);
        return (venation == 0 ? InnerPowerVenationFirstBackgroundImageIndex : InnerPowerVenationOtherBackgroundImageIndex) + (normalizedSex * 2);
    }

    public static int GetInnerPowerVenationTitleImageIndex(int venationIndex) =>
        InnerPowerVenationTitleImageIndex + NormalizeVenationIndex(venationIndex);

    public static int GetInnerPowerVenationOverlayImageIndex(int venationIndex) =>
        InnerPowerVenationOverlayImageIndex + NormalizeVenationIndex(venationIndex);

    public static int GetInnerPowerVenationBlendImageIndex(int venationIndex, int level) =>
        InnerPowerVenationBlendImageIndex + (NormalizeVenationIndex(venationIndex) * 10) + NormalizeVenationLevel(level);

    public static LegacyStateWindowRect GetInnerPowerVenationRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerVenationLeft, windowTop + InnerPowerVenationTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerVenationTitleRect(int windowLeft, int windowTop, int width, int height) =>
        new(
            windowLeft + InnerPowerVenationLeft + InnerPowerVenationTitleLeftOffset,
            windowTop + InnerPowerVenationTop + InnerPowerVenationTitleTopOffset,
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerVenationButtonRect(int windowLeft, int windowTop, int venationIndex, int width, int height) =>
        new(
            windowLeft + InnerPowerVenationButtonLeft,
            windowTop + InnerPowerVenationButtonTop + (NormalizeVenationIndex(venationIndex) * InnerPowerVenationButtonStepY),
            Math.Max(0, width),
            Math.Max(0, height));

    public static int GetInnerPowerVenationButtonImageIndex(int activeVenationIndex, int venationIndex) =>
        NormalizeVenationIndex(activeVenationIndex) == NormalizeVenationIndex(venationIndex)
            ? InnerPowerVenationButtonImageIndex
            : InnerPowerVenationButtonInactiveImageIndex;

    public static LegacyStateWindowRect GetInnerPowerVenationTrainButtonRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerVenationTrainButtonLeft, windowTop + InnerPowerVenationTrainButtonTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerVenationPointRect(int windowLeft, int windowTop, int venationIndex, int pointIndex, int width, int height) =>
        new(
            windowLeft + InnerPowerVenationPointLefts[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)],
            windowTop + InnerPowerVenationPointTops[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)],
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerVenationPointLabelRect(int windowLeft, int windowTop, int venationIndex, int pointIndex) =>
        new(
            windowLeft + InnerPowerVenationPointLabelLefts[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)],
            windowTop + InnerPowerVenationPointLabelTops[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)],
            NormalizePointIndex(pointIndex) == 0 ? InnerPowerVenationPointLabelFirstWidth : InnerPowerVenationPointLabelOtherWidth,
            InnerPowerVenationPointLabelHeight);

    public static int GetInnerPowerVenationPointImageIndex(int level, int openedPoint, int pointIndex, bool flash)
    {
        int point = NormalizePointIndex(pointIndex) + 1;
        int opened = Math.Clamp(openedPoint, 0, InnerPowerVenationPointCount);
        if (point <= opened)
            return InnerPowerVenationPointOpenedImageIndex;

        if (flash && point == opened + 1)
        {
            int normalizedLevel = NormalizeVenationLevel(level);
            return normalizedLevel is >= 2 and <= InnerPowerVenationMaxLevel
                ? InnerPowerVenationPointFlashBaseImageIndex + normalizedLevel
                : InnerPowerVenationPointFlashDefaultImageIndex;
        }

        return InnerPowerVenationPointImageIndex;
    }

    public static bool IsInnerPowerVenationButtonVisible(int venationIndex, int previousVenationPoint)
    {
        int index = NormalizeVenationIndex(venationIndex);
        return index == 0 || previousVenationPoint >= InnerPowerVenationPointCount;
    }

    public static string GetInnerPowerVenationName(int venationIndex) =>
        InnerPowerVenationNames[NormalizeVenationIndex(venationIndex)];

    public static string GetInnerPowerVenationPointName(int venationIndex, int pointIndex) =>
        InnerPowerVenationPointNames[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)];

    public static string GetInnerPowerVenationPointHint(int venationIndex, int pointIndex) =>
        InnerPowerVenationPointHints[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)];

    public static string GetInnerPowerVenationLevelLabel(int level) =>
        InnerPowerVenationLevelLabels[NormalizeVenationLevel(level)];

    public static int GetInnerPowerVenationNeedLevel(int venationIndex, int pointIndex) =>
        InnerPowerVenationNeedLevels[NormalizeVenationIndex(venationIndex), NormalizePointIndex(pointIndex)];

    public static int GetInnerPowerVenationNeedleCount(int venationIndex, int level)
    {
        int normalizedLevel = Math.Clamp(level, 1, InnerPowerVenationPointCount);
        return InnerPowerVenationNeedleCounts[NormalizeVenationIndex(venationIndex), normalizedLevel - 1];
    }

    public static string GetInnerPowerVenationJobSeriesSkillName(int job, int venationIndex) =>
        InnerPowerVenationJobSeriesSkills[Math.Clamp(job, 0, 2), NormalizeVenationIndex(venationIndex)];

    public static LegacyStateVenationPointLayout GetInnerPowerVenationPointLayout(
        int windowLeft,
        int windowTop,
        int venationIndex,
        int pointIndex,
        int pointWidth = InnerPowerVenationPointDefaultWidth,
        int pointHeight = InnerPowerVenationPointDefaultHeight)
    {
        int venation = NormalizeVenationIndex(venationIndex);
        int point = NormalizePointIndex(pointIndex);
        return new LegacyStateVenationPointLayout(
            GetInnerPowerVenationPointRect(windowLeft, windowTop, venation, point, pointWidth, pointHeight),
            GetInnerPowerVenationPointLabelRect(windowLeft, windowTop, venation, point),
            InnerPowerVenationPointNames[venation, point],
            InnerPowerVenationPointHints[venation, point],
            InnerPowerVenationNeedLevels[venation, point],
            InnerPowerVenationNeedleCounts[venation, point]);
    }

    public static LegacyStateWindowRect GetInnerPowerSeriesBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerSeriesLeft, windowTop + InnerPowerSeriesTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerSeriesRandomButtonRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerSeriesRandomButtonLeft, windowTop + InnerPowerSeriesRandomButtonTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerSeriesKeyButtonRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + InnerPowerSeriesKeyButtonLeft, windowTop + InnerPowerSeriesKeyButtonTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerSeriesSlotRect(int windowLeft, int windowTop, int slotIndex, int width, int height) =>
        new(
            windowLeft + InnerPowerSeriesSlotLeft + (Math.Clamp(slotIndex, 0, InnerPowerSeriesMaxSlots - 1) * InnerPowerSeriesSlotStepX),
            windowTop + InnerPowerSeriesSlotTop,
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyStateWindowRect GetInnerPowerSeriesListBoxRect(int slotLeft, int slotTop, int slotHeight, int width, int height) =>
        new(slotLeft - 2, slotTop + Math.Max(0, slotHeight) + 1, Math.Max(0, width), Math.Max(0, height));

    public static bool TryGetInnerPowerSeriesRowLayout(
        int seriesIndex,
        int windowLeft,
        int windowTop,
        out LegacyStateSeriesSkillRowLayout layout)
    {
        layout = default;
        if ((uint)seriesIndex >= InnerPowerSeriesMaxSlots)
            return false;

        int rowIndex = seriesIndex + InnerPowerSeriesRowStartOffset;
        if ((uint)rowIndex >= (uint)MagicIconTops.Length)
            return false;

        int bbx = windowLeft + InnerPowerSeriesLeft;
        int bby = windowTop + InnerPowerSeriesTop;
        int rowNameY = bby + InnerPowerSeriesRowNameTopOffset + (rowIndex * MagicLineHeight);
        int rowLevelY = bby + InnerPowerSeriesRowLevelTopOffset + (rowIndex * MagicLineHeight);
        var buttonRect = new LegacyStateWindowRect(windowLeft + MagicIconLeft, windowTop + MagicIconTops[rowIndex], MagicIconWidth, MagicIconHeight);

        layout = new LegacyStateSeriesSkillRowLayout(
            buttonRect,
            buttonRect.Left + InnerPowerSeriesRowIconOffsetX,
            buttonRect.Top + InnerPowerSeriesRowIconOffsetY,
            bbx + MagicTextLeftOffset,
            rowLevelY,
            bbx + MagicTextLeftOffset + 26,
            rowLevelY,
            bbx + MagicTextLeftOffset,
            rowNameY,
            bbx + MagicTextLeftOffset + 16,
            rowLevelY,
            bbx + MagicTextLeftOffset + 46,
            rowLevelY,
            new LegacyStateWindowRect(bbx, rowNameY, 210, MagicLineHeight));
        return true;
    }

    public static bool IsInnerPowerSeriesSkillMagicId(int magicId) =>
        magicId is >= InnerPowerSeriesMinMagicId and <= InnerPowerSeriesMaxMagicId;

    public static int GetInnerPowerSeriesSkillIconImageIndex(int magicId) => magicId switch
    {
        100 => 950,
        101 => 952,
        102 => 956,
        103 => 954,
        104 => 942,
        105 => 946,
        106 => 940,
        107 => 944,
        108 => 934,
        109 => 936,
        110 => 932,
        111 => 930,
        112 => 944,
        _ => -1
    };

    public static int GetInnerPowerSeriesSkillCriticalRateBonus(int skillLevel, int seriesIndex)
    {
        int level = Math.Clamp(skillLevel, 0, InnerPowerSeriesLevelDamageExRates.Length - 1);
        int index = Math.Clamp(seriesIndex, 0, InnerPowerSeriesPositionDamageExRates.Length - 1);
        return InnerPowerSeriesLevelDamageExRates[level] + InnerPowerSeriesPositionDamageExRates[index];
    }

    public static bool ShouldUseInnerPowerSeriesSpecialSlotWuiImage(int slotIndex, int slotValue) =>
        Math.Clamp(slotIndex, 0, InnerPowerSeriesMaxSlots - 1) == InnerPowerSeriesMaxSlots - 1 && slotValue == 0;

    public static int GetInnerPowerSeriesSlotWMainImageIndex(int slotIndex, int slotValue, int seriesSkillCount, bool downed)
    {
        int slot = Math.Clamp(slotIndex, 0, InnerPowerSeriesMaxSlots - 1);
        int down = downed ? 1 : 0;
        if (slotValue == 1)
            return InnerPowerSeriesRandomSlotImageIndex + down;

        int icon = GetInnerPowerSeriesSkillIconImageIndex(slotValue);
        if (icon > 0)
            return icon + down;

        if (Math.Max(0, seriesSkillCount) > 0)
            return InnerPowerSeriesSlotImageIndex + (slot * 2) + down;

        return slot == InnerPowerSeriesMaxSlots - 1
            ? InnerPowerSeriesRandomSlotImageIndex + down
            : InnerPowerSeriesDisabledSlotImageIndex + slot;
    }

    public static bool TryGetPageFromWindowLocalPoint(
        int localX,
        int localY,
        out LegacyStateWindowPage page)
    {
        page = default;
        if (localX < TabHitLeftInclusive || localX > TabHitRightInclusive)
            return false;

        if (localY >= TabHitEquipTopInclusive && localY <= TabHitEquipBottomInclusive)
            page = LegacyStateWindowPage.Equip;
        else if (localY >= TabHitAbilityTopInclusive && localY <= TabHitAbilityBottomInclusive)
            page = LegacyStateWindowPage.Ability;
        else if (localY >= TabHitAttributeTopInclusive && localY <= TabHitAttributeBottomInclusive)
            page = LegacyStateWindowPage.Attribute;
        else if (localY >= TabHitMagicTopInclusive && localY <= TabHitMagicBottomInclusive)
            page = LegacyStateWindowPage.Magic;
        else
            return false;

        return true;
    }

    public static bool TryGetUseSlotRect(int windowLeft, int windowTop, int slotIndex, out LegacyStateWindowRect rect)
    {
        rect = slotIndex switch
        {
            Grobal2.U_NECKLACE => new LegacyStateWindowRect(windowLeft + 168, windowTop + 87, 34, 31),
            Grobal2.U_HELMET => new LegacyStateWindowRect(windowLeft + 115, windowTop + 93, 18, 18),
            Grobal2.U_RIGHTHAND => new LegacyStateWindowRect(windowLeft + 168, windowTop + 125, 34, 31),
            Grobal2.U_ARMRINGR => new LegacyStateWindowRect(windowLeft + 42, windowTop + 176, 34, 31),
            Grobal2.U_ARMRINGL => new LegacyStateWindowRect(windowLeft + 168, windowTop + 176, 34, 31),
            Grobal2.U_RINGR => new LegacyStateWindowRect(windowLeft + 42, windowTop + 215, 34, 31),
            Grobal2.U_RINGL => new LegacyStateWindowRect(windowLeft + 168, windowTop + 215, 34, 31),
            Grobal2.U_WEAPON => new LegacyStateWindowRect(windowLeft + 47, windowTop + 80, 47, 87),
            Grobal2.U_DRESS => new LegacyStateWindowRect(windowLeft + 96, windowTop + 122, 53, 112),
            Grobal2.U_BUJUK => new LegacyStateWindowRect(windowLeft + 42, windowTop + 254, 34, 31),
            Grobal2.U_BELT => new LegacyStateWindowRect(windowLeft + 84, windowTop + 254, 34, 31),
            Grobal2.U_BOOTS => new LegacyStateWindowRect(windowLeft + 126, windowTop + 254, 34, 31),
            Grobal2.U_CHARM => new LegacyStateWindowRect(windowLeft + 168, windowTop + 254, 34, 31),
            _ => default
        };

        return rect.Width > 0 && rect.Height > 0;
    }

    public static bool IsUseSlotIndex(int slotIndex) =>
        slotIndex >= Grobal2.U_DRESS && slotIndex <= Grobal2.U_HELMETEX;

    public static bool CanUseSlotReceiveMouseDown(bool rightButton) =>
        !rightButton || UseSlotRightClickEnabled;

    public static bool ShouldDrawStandaloneUseItemPanelFallback() =>
        StandaloneUseItemPanelFallbackEnabled;

    public static bool ShouldHitTestStandaloneUseItemPanelFallback() =>
        StandaloneUseItemPanelFallbackEnabled;

    public static int GetUseMovingIndex(int slotIndex, bool hero)
    {
        if (!IsUseSlotIndex(slotIndex))
            return 0;

        int offset = hero ? HeroMovingIndexOffset : 0;
        return -(slotIndex + 1 + offset);
    }

    public static bool TryGetUseSlotFromMovingIndex(int movingIndex, bool hero, out int slotIndex)
    {
        slotIndex = -1;
        if (movingIndex >= 0)
            return false;

        int offset = hero ? HeroMovingIndexOffset : 0;
        int decoded = -movingIndex - 1 - offset;
        if (!IsUseSlotIndex(decoded))
            return false;

        slotIndex = decoded;
        return true;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildTabTextLines(
        LegacyStateWindowPage activePage,
        int windowLeft,
        int windowTop)
    {
        var lines = new List<LegacyStateWindowTextLine>(TabLabels.Length * 2);
        int x = windowLeft + TabLeft + TabTextLeft;
        int y0 = windowTop + TabTop + TabTextTop;
        for (int i = 0; i < TabLabels.Length; i++)
        {
            string label = TabLabels[i];
            int colorIndex = i == (int)activePage ? TabActiveColorIndex : TabInactiveColorIndex;
            int y = y0 + (TabStepY * i);
            lines.Add(CreatePaletteBold(label[0].ToString(), x, y, colorIndex));
            if (label.Length > 1)
                lines.Add(CreatePaletteBold(label[1].ToString(), x, y + TabTextLineHeight, colorIndex));
        }

        return lines;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildInnerPowerTabTextLines(
        int activePage,
        int windowLeft,
        int windowTop)
    {
        var lines = new List<LegacyStateWindowTextLine>(InnerPowerTabLabels.Length * 2);
        int x = windowLeft + TabLeft + TabTextLeft;
        int y0 = windowTop + TabTop + TabTextTop;
        int active = Math.Clamp(activePage, 0, TabCount - 1);
        for (int i = 0; i < InnerPowerTabLabels.Length; i++)
        {
            string label = InnerPowerTabLabels[i];
            int colorIndex = i == active ? TabActiveColorIndex : TabInactiveColorIndex;
            int y = y0 + (TabStepY * i);
            lines.Add(CreatePaletteBold(label[0].ToString(), x, y, colorIndex));
            if (label.Length > 1)
                lines.Add(CreatePaletteBold(label[1].ToString(), x, y + TabTextLineHeight, colorIndex));
        }

        return lines;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildAbilityTextLines(
        Ability ability,
        int windowLeft,
        int windowTop)
    {
        int x = windowLeft + AbilityTextLeft;
        int y = windowTop + AbilityTextTop;
        var lines = new List<LegacyStateWindowTextLine>(7)
        {
            CreatePlain(FormatMinMax(ability.AC), x, y + 2, ClWhite),
            CreatePlain(FormatMinMax(ability.MAC), x, y + 22, ClWhite),
            CreatePlain(FormatMinMax(ability.DC), x, y + 42, ClWhite),
            CreatePlain(FormatMinMax(ability.MC), x, y + 62, ClWhite),
            CreatePlain(FormatMinMax(ability.SC), x, y + 82, ClWhite),
            CreatePlain($"{ability.HP.ToString(CultureInfo.InvariantCulture)}/{ability.MaxHP.ToString(CultureInfo.InvariantCulture)}", x, y + 102, ClWhite),
            CreatePlain($"{ability.MP.ToString(CultureInfo.InvariantCulture)}/{ability.MaxMP.ToString(CultureInfo.InvariantCulture)}", x, y + 122, ClWhite)
        };

        return lines;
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
        int diamond,
        int gird,
        uint gameGold,
        byte iPowerRecover,
        int windowLeft,
        int windowTop)
    {
        int labelX = windowLeft + AttributeTextLeft;
        int valueX = labelX + AttributeValueOffsetX;
        int y = windowTop + AttributeTextTop;
        var lines = new List<LegacyStateWindowTextLine>(32);

        AddPair(0, "当前经验", ability.Exp.ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(1, "升级经验", ability.MaxExp.ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(2, "背包重量", $"{ability.Weight.ToString(CultureInfo.InvariantCulture)}/{ability.MaxWeight.ToString(CultureInfo.InvariantCulture)}", ability.Weight > ability.MaxWeight ? ClRed : ClSilver);
        AddPair(3, "穿戴重量", $"{ability.WearWeight.ToString(CultureInfo.InvariantCulture)}/{ability.MaxWearWeight.ToString(CultureInfo.InvariantCulture)}", ability.WearWeight > ability.MaxWearWeight ? ClRed : ClSilver);
        AddPair(4, "腕力", $"{ability.HandWeight.ToString(CultureInfo.InvariantCulture)}/{ability.MaxHandWeight.ToString(CultureInfo.InvariantCulture)}", ability.HandWeight > ability.MaxHandWeight ? ClRed : ClSilver);
        AddPair(5, "准确度", hitPoint.ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(6, "敏捷度", speedPoint.ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(7, "魔法躲避", $"+{(antiMagic * 10).ToString(CultureInfo.InvariantCulture)}%", ClSilver);
        AddPair(8, "毒物躲避", $"+{(antiPoison * 10).ToString(CultureInfo.InvariantCulture)}%", ClSilver);
        AddPair(9, "中毒恢复", $"+{(poisonRecover * 10).ToString(CultureInfo.InvariantCulture)}%", ClSilver);
        AddPair(10, "体力恢复", $"+{(healthRecover * 10).ToString(CultureInfo.InvariantCulture)}%", ClSilver);
        AddPair(11, "魔法恢复", $"+{(spellRecover * 10).ToString(CultureInfo.InvariantCulture)}%", ClSilver);
        AddPair(12, "金刚石数", Math.Max(0, diamond).ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(13, "灵符数量", Math.Max(0, gird).ToString(CultureInfo.InvariantCulture), ClSilver);
        AddPair(14, "元宝数量", gameGold.ToString(CultureInfo.InvariantCulture), ClYellow, labelColor: ClYellow);
        AddPair(15, "内力恢复", iPowerRecover.ToString(CultureInfo.InvariantCulture), ClSilver);

        return lines;

        void AddPair(int row, string label, string value, int valueColor, int labelColor = ClSilver)
        {
            int rowY = y + (row * AttributeLineHeight);
            lines.Add(CreatePlain(label, labelX, rowY, labelColor));
            lines.Add(CreatePlain(value, valueX, rowY, valueColor));
        }
    }

    public static bool TryBuildHumAttributeTextLine(
        byte attribute,
        int windowLeft,
        int windowTop,
        out LegacyStateWindowTextLine line)
    {
        if (attribute is < 1 or > 5)
        {
            line = default;
            return false;
        }

        line = new LegacyStateWindowTextLine(
            HumAttributeLabels[attribute],
            windowLeft + HumAttributeTextLeft,
            windowTop + HumAttributeTextTop,
            HumAttributeColorIndexes[attribute],
            ForegroundIsPaletteIndex: true,
            ClBlack,
            LegacyTextDrawMode.BoldOutline,
            HumAttributeTextFontSizeDip,
            FontBold: false);
        return true;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildInnerPowerInfoTextLines(
        int level,
        long exp,
        long nextExp,
        int currentPower,
        int maxPower,
        byte recover,
        byte addDamage,
        byte decDamage,
        int windowLeft,
        int windowTop)
    {
        int labelX = windowLeft + InnerPowerInfoTextLeft;
        int valueX = labelX + InnerPowerInfoValueOffsetX;
        int labelY = windowTop + InnerPowerInfoTextTop;
        var lines = new List<LegacyStateWindowTextLine>(InnerPowerInfoLabels.Length * 2);

        string[] values =
        [
            Math.Max(0, level).ToString(CultureInfo.InvariantCulture),
            exp.ToString(CultureInfo.InvariantCulture),
            nextExp.ToString(CultureInfo.InvariantCulture),
            $"{Math.Max(0, currentPower).ToString(CultureInfo.InvariantCulture)}/{Math.Max(0, maxPower).ToString(CultureInfo.InvariantCulture)}",
            recover.ToString(CultureInfo.InvariantCulture),
            addDamage.ToString(CultureInfo.InvariantCulture),
            decDamage.ToString(CultureInfo.InvariantCulture)
        ];

        for (int i = 0; i < InnerPowerInfoLabels.Length; i++)
        {
            int y = labelY + (i * InnerPowerInfoRowHeight);
            lines.Add(CreateBoldTColor(InnerPowerInfoLabels[i], labelX, y, ClSilver));
            lines.Add(CreatePlain(values[i], valueX, y + InnerPowerInfoValueOffsetY, ClSilver));
        }

        return lines;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildInnerPowerVenationTextLines(
        int activeVenationIndex,
        int level,
        int windowLeft,
        int windowTop)
    {
        int venation = NormalizeVenationIndex(activeVenationIndex);
        var lines = new List<LegacyStateWindowTextLine>(1 + InnerPowerVenationCount + 1 + InnerPowerVenationPointCount);

        lines.Add(CreatePaletteBoldDefault(
            GetInnerPowerVenationLevelLabel(level),
            windowLeft + InnerPowerVenationLeft + InnerPowerVenationLevelTextLeftOffset,
            windowTop + InnerPowerVenationTop + InnerPowerVenationLevelTextTopOffset,
            InnerPowerVenationLevelColorIndex));

        for (int i = 0; i < InnerPowerVenationCount; i++)
        {
            int colorIndex = i == venation ? InnerPowerVenationButtonActiveColorIndex : InnerPowerVenationButtonInactiveColorIndex;
            lines.Add(CreatePaletteBoldDefault(
                InnerPowerVenationNames[i],
                windowLeft + InnerPowerVenationButtonLeft + InnerPowerVenationButtonTextOffsetX,
                windowTop + InnerPowerVenationButtonTop + (i * InnerPowerVenationButtonStepY) + InnerPowerVenationButtonTextOffsetY,
                colorIndex));
        }

        lines.Add(CreatePaletteBoldDefault(
            "修炼" + InnerPowerVenationNames[venation],
            windowLeft + InnerPowerVenationTrainButtonLeft + InnerPowerVenationTrainButtonTextOffsetX,
            windowTop + InnerPowerVenationTrainButtonTop + InnerPowerVenationTrainButtonTextOffsetY,
            InnerPowerVenationButtonActiveColorIndex));

        for (int i = 0; i < InnerPowerVenationPointCount; i++)
        {
            LegacyStateWindowRect labelRect = GetInnerPowerVenationPointLabelRect(windowLeft, windowTop, venation, i);
            lines.Add(CreatePaletteBoldDefault(
                InnerPowerVenationPointNames[venation, i],
                labelRect.Left,
                labelRect.Top,
                InnerPowerVenationButtonActiveColorIndex));
        }

        return lines;
    }

    public static IReadOnlyList<LegacyStateWindowTextLine> BuildInnerPowerSeriesSkillTextLines(
        IReadOnlyList<ClientMagic> seriesSkills,
        int windowLeft,
        int windowTop)
    {
        int count = Math.Min(seriesSkills.Count, InnerPowerSeriesMaxSlots);
        var lines = new List<LegacyStateWindowTextLine>(count * 3);
        for (int i = 0; i < count; i++)
        {
            ClientMagic magic = seriesSkills[i];
            if (!TryGetInnerPowerSeriesRowLayout(i, windowLeft, windowTop, out LegacyStateSeriesSkillRowLayout row))
                continue;

            string name = magic.Def.MagicNameString;
            if (string.IsNullOrWhiteSpace(name))
                name = $"#{magic.Def.MagicId.ToString(CultureInfo.InvariantCulture)}";

            int trainLevel = Math.Min(14, (int)magic.Level);
            int criticalRate = GetInnerPowerSeriesSkillCriticalRateBonus(trainLevel, i);
            lines.Add(CreatePlain(
                $"{name} +{criticalRate.ToString(CultureInfo.InvariantCulture)}%暴击",
                row.NameX,
                row.NameY,
                ClSilver));
            lines.Add(CreatePlain(magic.Level.ToString(CultureInfo.InvariantCulture), row.LevelTextX, row.LevelTextY, ClSilver));

            uint maxTrain = magic.Def.GetMaxTrain(Math.Min(3, trainLevel));
            if (maxTrain > 0)
            {
                string trainText = trainLevel < magic.Def.TrainLv
                    ? $"{magic.CurTrain.ToString(CultureInfo.InvariantCulture)}/{maxTrain.ToString(CultureInfo.InvariantCulture)}"
                    : "-";
                lines.Add(CreatePlain(trainText, row.TrainTextX, row.TrainTextY, ClSilver));
            }
        }

        return lines;
    }

    public static string FormatInnerPowerVenationTrainConfirm(int venationIndex, int level, int job)
    {
        int venation = NormalizeVenationIndex(venationIndex);
        int normalizedLevel = Math.Clamp(level, 1, InnerPowerVenationPointCount);
        string levelName = InnerPowerVenationLevelNames[normalizedLevel];
        string skill = GetInnerPowerVenationJobSeriesSkillName(job, venation);
        int needleCount = GetInnerPowerVenationNeedleCount(venation, normalizedLevel);

        return normalizedLevel == 1
            ? string.Create(CultureInfo.InvariantCulture, $"修炼{InnerPowerVenationNames[venation]}到{levelName}重，需要{levelName}级金针{needleCount}枚。修炼后，能够\n获得连击技招式-{skill}")
            : string.Create(CultureInfo.InvariantCulture, $"修炼{InnerPowerVenationNames[venation]}到{levelName}重，需要{levelName}级金针{needleCount}枚。修炼后，提升\n{skill}的暴击率和暴击威力");
    }

    public static string FormatInnerPowerVenationTrainUnavailable(int venationIndex, int level)
    {
        string venation = GetInnerPowerVenationName(venationIndex);
        return level <= 0
            ? $"{venation}的目前未打通，不可修炼经络"
            : $"{venation}已修炼到最高级了";
    }

    public static string FormatInnerPowerVenationBreakPointConfirm(int venationIndex, int pointIndex)
    {
        string pointName = GetInnerPowerVenationPointName(venationIndex, pointIndex);
        string hint = GetInnerPowerVenationPointHint(venationIndex, pointIndex);
        return $"使用舒经活络丸有几率打通{pointName}穴，{hint}。您是否要尝试打通\n该穴位？";
    }

    public static string FormatInnerPowerVenationBreakPointLevelTooLow(int venationIndex, int pointIndex) =>
        $"你的内功等级不够,请努力修炼,早日打通{GetInnerPowerVenationName(venationIndex)}的{GetInnerPowerVenationPointName(venationIndex, pointIndex)}穴位";

    public static string FormatInnerPowerVenationBreakPointUnavailable(int venationIndex, int pointIndex) =>
        $"{GetInnerPowerVenationName(venationIndex)}的{GetInnerPowerVenationPointName(venationIndex, pointIndex)}穴位目前不可打通";

    public static int GetInnerPowerNeedPower(int level)
    {
        int clamped = Math.Clamp(level, 1, MaxInnerPowerLevel);
        return (clamped * clamped) + 10;
    }

    public static long GetInnerPowerNeedExp(int level, bool hero)
    {
        long clamped = Math.Clamp(level, 1, MaxInnerPowerLevel);
        long exp = (200L * clamped * clamped * clamped) + ((hero ? 14240L : 13940L) * clamped * clamped) + (hero ? 62400L : 55330L);
        return Math.Min(exp, 4_200_000_000L);
    }

    public static bool TryGetMagicRowLayout(
        int rowIndex,
        int windowLeft,
        int windowTop,
        out LegacyStateMagicRowLayout layout)
    {
        layout = default;
        if ((uint)rowIndex >= (uint)MagicIconTops.Length)
            return false;

        int bbx = windowLeft + MagicListLeft;
        int bby = windowTop + MagicListTop;
        int rowY = bby + MagicTextTopOffset + (rowIndex * MagicLineHeight);
        int levelY = rowY + MagicLevelTextYOffset;

        layout = new LegacyStateMagicRowLayout(
            new LegacyStateWindowRect(windowLeft + MagicIconLeft, windowTop + MagicIconTops[rowIndex], MagicIconWidth, MagicIconHeight),
            bbx + MagicKeyIconLeftOffset,
            rowY,
            bbx + MagicTextLeftOffset,
            levelY,
            bbx + MagicTextLeftOffset + 26,
            levelY,
            bbx + MagicTextLeftOffset,
            rowY,
            bbx + MagicTextLeftOffset + 16,
            levelY,
            bbx + MagicTextLeftOffset + 46,
            levelY,
            new LegacyStateWindowRect(bbx, rowY, 210, MagicLineHeight));
        return true;
    }

    public static LegacyStateWindowTextLine BuildMagicPageNumberLine(
        int currentPage,
        int magicCount,
        int windowLeft,
        int windowTop)
    {
        int pageCount = (Math.Max(0, magicCount) + (MagicPageSize - 1)) / MagicPageSize;
        string text = $"{(Math.Max(0, currentPage) + 1).ToString(CultureInfo.InvariantCulture)}/{pageCount.ToString(CultureInfo.InvariantCulture)}";
        return CreatePaletteBold(
            text,
            windowLeft + MagicListLeft + MagicPageNumberLeftOffset,
            windowTop + MagicListTop + MagicPageNumberTopOffset,
            MagicPageNumberColorIndex);
    }

    public static int GetMagicPageCount(int magicCount) =>
        (Math.Max(0, magicCount) + (MagicPageSize - 1)) / MagicPageSize;

    public static int GetMagicMaxPage(int magicCount) =>
        Math.Max(0, GetMagicPageCount(magicCount) - 1);

    public static int ApplyMagicPageDelta(int currentPage, int delta, int magicCount) =>
        Math.Clamp(currentPage + delta, 0, GetMagicMaxPage(magicCount));

    public static int GetMagicKeyIconIndex(byte key) => ((char)key) switch
    {
        'E' => 148,
        'F' => 149,
        'G' => 150,
        'H' => 151,
        'I' => 152,
        'J' => 153,
        'K' => 154,
        'L' => 155,
        '1' => 156,
        '2' => 157,
        '3' => 158,
        '4' => 159,
        '5' => 160,
        '6' => 161,
        '7' => 162,
        '8' => 163,
        _ => 0
    };

    public static bool Contains(LegacyStateWindowRect rect, int x, int y) => rect.Contains(x, y);

    private static LegacyStateWindowTextLine CreatePlain(string text, int x, int y, int color) =>
        new(
            text,
            x,
            y,
            color,
            ForegroundIsPaletteIndex: false,
            ClBlack,
            LegacyTextDrawMode.Plain,
            LegacyTextRenderingRules.DefaultFontSizeDip,
            FontBold: false);

    private static LegacyStateWindowTextLine CreatePaletteBold(string text, int x, int y, int colorIndex) =>
        new(
            text,
            x,
            y,
            colorIndex,
            ForegroundIsPaletteIndex: true,
            ClBlack,
            LegacyTextDrawMode.BoldOutline,
            TabFontSizeDip,
            FontBold: true);

    private static LegacyStateWindowTextLine CreatePaletteBoldDefault(string text, int x, int y, int colorIndex) =>
        new(
            text,
            x,
            y,
            colorIndex,
            ForegroundIsPaletteIndex: true,
            ClBlack,
            LegacyTextDrawMode.BoldOutline,
            LegacyTextRenderingRules.DefaultFontSizeDip,
            FontBold: false);

    private static LegacyStateWindowTextLine CreateBoldTColor(string text, int x, int y, int color) =>
        new(
            text,
            x,
            y,
            color,
            ForegroundIsPaletteIndex: false,
            ClBlack,
            LegacyTextDrawMode.BoldOutline,
            LegacyTextRenderingRules.DefaultFontSizeDip,
            FontBold: false);

    private static int NormalizeVenationIndex(int venationIndex) =>
        Math.Clamp(venationIndex, 0, InnerPowerVenationCount - 1);

    private static int NormalizePointIndex(int pointIndex) =>
        Math.Clamp(pointIndex, 0, InnerPowerVenationPointCount - 1);

    private static int NormalizeVenationLevel(int level) =>
        Math.Clamp(level, 0, InnerPowerVenationMaxLevel);

    private static string FormatMinMax(int packed)
    {
        int lo = packed & 0xFFFF;
        int hi = (packed >> 16) & 0xFFFF;
        return string.Create(CultureInfo.InvariantCulture, $"{lo}-{hi}");
    }
}
