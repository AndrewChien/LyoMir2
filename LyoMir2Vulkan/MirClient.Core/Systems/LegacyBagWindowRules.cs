using System.Globalization;
using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyBagWindowTextKind
{
    Gold = 0,
    Diamond = 1,
    GameGird = 2,
    GameGold = 3,
    RefreshBag = 4,
    RefreshHeroBag = 5
}

public readonly record struct LegacyBagWindowTextLine(
    LegacyBagWindowTextKind Kind,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyBagGridRect(int Left, int Top, int Width, int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;

    public bool Contains(int x, int y) =>
        x >= Left &&
        x < RightExclusive &&
        y >= Top &&
        y < BottomExclusive;
}

public static class LegacyBagWindowRules
{
    public const int WindowImageIndex = 180;
    public const bool StandaloneBagGridFallbackEnabled = false;
    public const bool UnsyncedLegacyGridCoordinateFallbackEnabled = false;
    public const int MainGridLeft = 29;
    public const int MainGridTop = 41;
    public const int MainGridWidth = 286;
    public const int MainGridHeight = 162;
    public const int MainGridColCount = 8;
    public const int MainGridRowCount = 5;
    public const int MainGridColWidth = 36;
    public const int MainGridRowHeight = 32;
    public const int MainGridFirstSlotIndex = 6;
    public const int HeroGridLeft = 17;
    public const int HeroGridTop = 14;
    public const int HeroGridColCount = 5;
    public const int HeroGridMinRows = 2;
    public const int HeroGridColWidth = 36;
    public const int HeroGridRowHeight = 32;
    public const int HeroGridDefaultVisibleSlots = 10;
    public const int HeroGridMaxVisibleSlots = 40;
    public const int HeroBagImageIndex10 = 375;
    public const int HeroBagImageIndex20 = 376;
    public const int HeroBagImageIndex30 = 377;
    public const int HeroBagImageIndex35 = 378;
    public const int HeroBagImageIndex40 = 379;
    public const int GameGoldButtonLeft = 218;
    public const int GameGoldButtonTop = 207;
    public const int GameGoldButtonImageIndex = 182;
    public const int RefineButtonLeft = 299;
    public const int RefineButtonTop = 212;
    public const int RefineButtonWidth = 32;
    public const int RefineButtonHeight = 32;
    public const int RefineButtonImageIndex = 183;
    public const int RefineButtonDownImageIndex = 184;
    public const int RefurbishButtonLeft = 238;
    public const int RefurbishButtonTop = 260;
    public const int RefurbishButtonImageIndex = 1614;
    public const int RefurbishButtonDownImageIndex = 1615;
    public const long ButtonClickThrottleMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;
    public const int GoldTextLeft = 72;
    public const int GoldTextTop = 212;
    public const int InfoTextLeft = 77;
    public const int InfoTextTop = 243;
    public const int InfoLineHeight = 14;
    public const int HeroRefreshLineOffsetY = 16;
    public const int TextForegroundTColor = LegacyTextRenderingRules.ClWhite;
    public const int TextBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.Plain;

    public static bool ShouldSuppressModernPanelFallbackAfterClassicAttempt(bool bagWindowVisible) =>
        bagWindowVisible;

    public static bool ShouldDrawStandaloneBagGridFallback() =>
        StandaloneBagGridFallbackEnabled;

    public static bool ShouldHitTestStandaloneBagGridFallback() =>
        StandaloneBagGridFallbackEnabled;

    public static bool ShouldHitTestUnsyncedLegacyGridCoordinateFallback() =>
        UnsyncedLegacyGridCoordinateFallbackEnabled;

    public static int GetHeroBagImageIndex(int heroBagSize)
    {
        if (heroBagSize == 20)
            return HeroBagImageIndex20;
        if (heroBagSize == 30)
            return HeroBagImageIndex30;
        if (heroBagSize == 35)
            return HeroBagImageIndex35;
        if (heroBagSize >= 10 && heroBagSize != 10)
            return HeroBagImageIndex40;

        return HeroBagImageIndex10;
    }

    public static int GetHeroBagVisibleSlotLimit(int slotCount, int heroBagSize)
    {
        int legacySize = heroBagSize >= HeroGridDefaultVisibleSlots
            ? Math.Min(heroBagSize, HeroGridMaxVisibleSlots)
            : HeroGridDefaultVisibleSlots;

        return Math.Clamp(legacySize, 0, Math.Max(0, slotCount));
    }

    public static int GetHeroBagGridRows(int slotCount, int heroBagSize)
    {
        int limit = GetHeroBagVisibleSlotLimit(slotCount, heroBagSize);
        return Math.Max(HeroGridMinRows, (limit + HeroGridColCount - 1) / HeroGridColCount);
    }

    public static bool TryResolveMainBagGridCell(int col, int row, int bagSlotCount, out int slotIndex)
    {
        slotIndex = -1;

        if ((uint)col >= MainGridColCount || (uint)row >= MainGridRowCount)
            return false;

        int realIndex = MainGridFirstSlotIndex + col + (row * MainGridColCount);
        if ((uint)realIndex >= (uint)Math.Max(0, bagSlotCount))
            return false;

        slotIndex = realIndex;
        return true;
    }

    public static bool TryResolveHeroBagGridCell(
        int col,
        int row,
        int heroSlotCount,
        int heroBagSize,
        out int slotIndex)
    {
        slotIndex = -1;

        if ((uint)col >= HeroGridColCount)
            return false;

        int visibleRows = GetHeroBagGridRows(heroSlotCount, heroBagSize);
        if ((uint)row >= (uint)visibleRows)
            return false;

        int realIndex = col + (row * HeroGridColCount);
        if ((uint)realIndex >= (uint)GetHeroBagVisibleSlotLimit(heroSlotCount, heroBagSize))
            return false;

        slotIndex = realIndex;
        return true;
    }

    public static bool TryGetMainBagGridSlotRect(
        int windowLeft,
        int windowTop,
        int slotIndex,
        int bagSlotCount,
        out LegacyBagGridRect rect)
    {
        rect = default;

        int cellIndex = slotIndex - MainGridFirstSlotIndex;
        if (cellIndex < 0)
            return false;

        int col = cellIndex % MainGridColCount;
        int row = cellIndex / MainGridColCount;
        if (!TryResolveMainBagGridCell(col, row, bagSlotCount, out int resolvedIndex) ||
            resolvedIndex != slotIndex)
        {
            return false;
        }

        rect = new LegacyBagGridRect(
            windowLeft + MainGridLeft + (col * MainGridColWidth),
            windowTop + MainGridTop + (row * MainGridRowHeight),
            MainGridColWidth,
            MainGridRowHeight);
        return true;
    }

    public static bool TryGetHeroBagGridSlotRect(
        int windowLeft,
        int windowTop,
        int slotIndex,
        int heroSlotCount,
        int heroBagSize,
        out LegacyBagGridRect rect)
    {
        rect = default;

        if (slotIndex < 0)
            return false;

        int col = slotIndex % HeroGridColCount;
        int row = slotIndex / HeroGridColCount;
        if (!TryResolveHeroBagGridCell(col, row, heroSlotCount, heroBagSize, out int resolvedIndex) ||
            resolvedIndex != slotIndex)
        {
            return false;
        }

        rect = new LegacyBagGridRect(
            windowLeft + HeroGridLeft + (col * HeroGridColWidth),
            windowTop + HeroGridTop + (row * HeroGridRowHeight),
            HeroGridColWidth,
            HeroGridRowHeight);
        return true;
    }

    public static IReadOnlyList<LegacyBagWindowTextLine> BuildMainBagTextLines(
        int windowLeft,
        int windowTop,
        bool drawGold,
        int gold,
        bool showGameGoldInfo,
        int diamond,
        int gameGird,
        uint gameGold,
        bool heroAvailable)
    {
        var lines = new List<LegacyBagWindowTextLine>(drawGold ? 4 : 3);

        if (drawGold)
        {
            lines.Add(CreateTextLine(
                LegacyBagWindowTextKind.Gold,
                FormatLegacyGold(gold),
                windowLeft + GoldTextLeft,
                windowTop + GoldTextTop));
        }

        int x = windowLeft + InfoTextLeft;
        int y = windowTop + InfoTextTop;
        if (showGameGoldInfo)
        {
            lines.Add(CreateTextLine(
                LegacyBagWindowTextKind.Diamond,
                "金刚石数 " + Math.Max(0, diamond).ToString(CultureInfo.InvariantCulture),
                x,
                y));
            lines.Add(CreateTextLine(
                LegacyBagWindowTextKind.GameGird,
                "灵符数量 " + Math.Max(0, gameGird).ToString(CultureInfo.InvariantCulture),
                x,
                y + InfoLineHeight));
            lines.Add(CreateTextLine(
                LegacyBagWindowTextKind.GameGold,
                "元宝数量 " + gameGold.ToString(CultureInfo.InvariantCulture),
                x,
                y + (InfoLineHeight * 2)));
        }
        else
        {
            lines.Add(CreateTextLine(
                LegacyBagWindowTextKind.RefreshBag,
                "CTRL+B 刷新包裹",
                x,
                y));

            if (heroAvailable)
            {
                lines.Add(CreateTextLine(
                    LegacyBagWindowTextKind.RefreshHeroBag,
                    "ALT+B  刷新英雄包裹",
                    x,
                    y + HeroRefreshLineOffsetY));
            }
        }

        return lines;
    }

    private static LegacyBagWindowTextLine CreateTextLine(
        LegacyBagWindowTextKind kind,
        string text,
        int x,
        int y) =>
        new(
            kind,
            text,
            x,
            y,
            TextForegroundTColor,
            TextBackgroundTColor,
            TextDrawMode);

    private static string FormatLegacyGold(int gold) =>
        gold.ToString("N0", CultureInfo.InvariantCulture);
}
