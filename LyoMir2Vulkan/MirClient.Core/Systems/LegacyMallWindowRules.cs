using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMallGridItemLayout(
    int CellX,
    int CellY,
    int CellWidth,
    int CellHeight,
    int IconX,
    int IconY,
    int TextX,
    int TextY);

public readonly record struct LegacyMallExplainText(string Summary, IReadOnlyList<string> DetailLines);

public readonly record struct LegacyMallPageTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyMallToggleButtonPosition(int X, int Y);

public readonly record struct LegacyMallButtonControlSpec(
    LegacyMallButtonKind Kind,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound,
    bool RequiresOpaqueHit);

public enum LegacyMallGridKind
{
    None = 0,
    Main = 1,
    Hot = 2
}

public enum LegacyMallButtonKind
{
    None = 0,
    Toggle = 1,
    Close = 2,
    Category = 3,
    PrevPage = 4,
    NextPage = 5,
    Buy = 6,
    Gift = 7,
    ActionClose = 8,
    Effect = 9
}

public enum LegacyMallButtonResourceLibrary
{
    None = 0,
    WMain = 1,
    WMain3 = 2
}

public readonly record struct LegacyMallGridHit(
    LegacyMallGridKind Kind,
    int Column,
    int Row,
    int ItemClass,
    int ItemIndex,
    bool VisibleCell);

public static class LegacyMallWindowRules
{
    public const int WindowImageIndex = 298;
    public const int ToggleButtonImageIndex = 297;
    public const int ToggleButtonRightOffset = 47;
    public const int ToggleButtonTop = 203;
    public const int InitialShopClass = 0;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound ToggleButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound WindowCloseButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound CategoryButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound PageButtonClickSound = MirLegacyClickSound.Glass;
    public const MirLegacyClickSound BuyButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound GiftButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound ActionCloseButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound EffectButtonClickSound = MirLegacyClickSound.None;

    public const int WindowCloseButtonX = 606;
    public const int WindowCloseButtonY = 5;

    public const int CategoryButtonImageStart = 299;
    public const int CategoryButtonX = 177;
    public const int CategoryButtonY = 14;
    public const int CategoryButtonStepX = 58;

    public const int BuyButtonImageIndex = 304;
    public const int GiftButtonImageIndex = 305;
    public const int ActionCloseButtonImageIndex = 306;
    public const int ActionButtonX = 329;
    public const int ActionButtonY = 365;
    public const int ActionButtonStepX = 58;

    public const int PagePrevButtonImageIndex = 388;
    public const int PageNextButtonImageIndex = 387;
    public const int PagePrevButtonX = 197;
    public const int PageNextButtonX = 287;
    public const int PageButtonY = 349;

    public const int MainGridX = 180;
    public const int MainGridY = 58;
    public const int MainGridWidth = 328;
    public const int MainGridHeight = 266;
    public const int MainGridColumns = 2;
    public const int MainGridRows = 5;
    public const int MainGridPageSize = 10;

    public const int HotGridX = 518;
    public const int HotGridY = 66;
    public const int HotGridWidth = 88;
    public const int HotGridHeight = 320;
    public const int HotGridColumns = 1;
    public const int HotGridRows = 5;

    public const int DetailTextX = MainGridX - 156;
    public const int DetailTextY = MainGridY + 198;
    public const int MainTextLineHeight = 15;
    public const int HotTextLineHeight = 12;
    public const int PageTextX = 230;
    public const int PageTextY = 351;
    public const int PageTextForegroundTColor = LegacyTextRenderingRules.ClSilver;
    public const int PageTextBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode PageTextDrawMode = LegacyTextDrawMode.BoldOutline;

    public const int EffectButtonX = 20;
    public const int EffectButtonY = 35;
    public const int EmptyEffectImageIndex = 380;
    public const int EffectInitialDelayMs = 200;
    public const int EffectAdvanceMs = 300;

    public static int MainCellWidth => MainGridWidth / MainGridColumns;
    public static int MainCellHeight => MainGridHeight / MainGridRows;
    public static int HotCellWidth => HotGridWidth / HotGridColumns;
    public static int HotCellHeight => HotGridHeight / HotGridRows;

    public static LegacyMallToggleButtonPosition GetToggleButtonPosition(
        int screenWidth,
        int screenHeight,
        int buttonWidth,
        int buttonHeight)
    {
        int maxX = Math.Max(0, screenWidth - Math.Max(0, buttonWidth));
        int maxY = Math.Max(0, screenHeight - Math.Max(0, buttonHeight));

        return new LegacyMallToggleButtonPosition(
            Math.Clamp(screenWidth - ToggleButtonRightOffset, 0, maxX),
            Math.Clamp(ToggleButtonTop, 0, maxY));
    }

    public static bool ShouldRequestInitialCategoryOnOpen(bool firstShopItem) => firstShopItem;

    public static bool ShouldShowToggleButton(
        bool clientConfigSet,
        bool buttonShopSet,
        bool buttonShopEnabled) =>
        !clientConfigSet || !buttonShopSet || buttonShopEnabled;

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static MirLegacyClickSound GetButtonClickSound(LegacyMallButtonKind button) =>
        button switch
        {
            LegacyMallButtonKind.Toggle => ToggleButtonClickSound,
            LegacyMallButtonKind.Close => WindowCloseButtonClickSound,
            LegacyMallButtonKind.Category => CategoryButtonClickSound,
            LegacyMallButtonKind.PrevPage or LegacyMallButtonKind.NextPage => PageButtonClickSound,
            LegacyMallButtonKind.Buy => BuyButtonClickSound,
            LegacyMallButtonKind.Gift => GiftButtonClickSound,
            LegacyMallButtonKind.ActionClose => ActionCloseButtonClickSound,
            LegacyMallButtonKind.Effect => EffectButtonClickSound,
            _ => MirLegacyClickSound.None
        };

    public static LegacyMallButtonControlSpec BuildButtonControlSpec(LegacyMallButtonKind button, int buttonClass = 0)
    {
        int imageIndex = GetButtonImageIndex(button, buttonClass);
        bool requiresOpaqueHit = imageIndex >= 0 && GetButtonResourceLibrary(button) != LegacyMallButtonResourceLibrary.None;
        return new LegacyMallButtonControlSpec(
            button,
            imageIndex,
            imageIndex,
            imageIndex,
            ButtonClickInvMs,
            GetButtonClickSound(button),
            requiresOpaqueHit);
    }

    public static int GetCategoryButtonImageIndex(int buttonClass) =>
        CategoryButtonImageStart + Math.Clamp(buttonClass, 0, 4);

    public static int GetButtonImageIndex(LegacyMallButtonKind button, int buttonClass = 0) =>
        button switch
        {
            LegacyMallButtonKind.Toggle => ToggleButtonImageIndex,
            LegacyMallButtonKind.Close => 64,
            LegacyMallButtonKind.Category => GetCategoryButtonImageIndex(buttonClass),
            LegacyMallButtonKind.PrevPage => PagePrevButtonImageIndex,
            LegacyMallButtonKind.NextPage => PageNextButtonImageIndex,
            LegacyMallButtonKind.Buy => BuyButtonImageIndex,
            LegacyMallButtonKind.Gift => GiftButtonImageIndex,
            LegacyMallButtonKind.ActionClose => ActionCloseButtonImageIndex,
            _ => -1
        };

    public static LegacyMallButtonResourceLibrary GetButtonResourceLibrary(LegacyMallButtonKind button) =>
        button switch
        {
            LegacyMallButtonKind.Toggle or
                LegacyMallButtonKind.Category or
                LegacyMallButtonKind.Buy or
                LegacyMallButtonKind.Gift or
                LegacyMallButtonKind.ActionClose => LegacyMallButtonResourceLibrary.WMain3,
            LegacyMallButtonKind.Close or
                LegacyMallButtonKind.PrevPage or
                LegacyMallButtonKind.NextPage => LegacyMallButtonResourceLibrary.WMain,
            _ => LegacyMallButtonResourceLibrary.None
        };

    public static bool IsButtonOpaqueHit(LegacyMallButtonKind button, IMirLegacyHitMask? hitMask, int localX, int localY, int buttonClass = 0)
    {
        if (GetButtonImageIndex(button, buttonClass) < 0 || GetButtonResourceLibrary(button) == LegacyMallButtonResourceLibrary.None || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }

    public static bool ShouldDrawButtonFace(LegacyMallButtonKind button, bool downed, bool selected) =>
        button switch
        {
            LegacyMallButtonKind.Category => selected,
            LegacyMallButtonKind.Toggle or
                LegacyMallButtonKind.Close or
                LegacyMallButtonKind.PrevPage or
                LegacyMallButtonKind.NextPage or
                LegacyMallButtonKind.Buy or
                LegacyMallButtonKind.Gift or
                LegacyMallButtonKind.ActionClose => downed,
            _ => false
        };

    public static bool UsesHoverFace(LegacyMallButtonKind button) => false;

    public static bool UsesDisabledFace(LegacyMallButtonKind button) => false;

    public static string FormatPageText(int page, int itemCount)
    {
        if (itemCount <= 0)
            return string.Empty;

        int maxPage = Math.Max(1, (itemCount + MainGridPageSize - 1) / MainGridPageSize);
        int currentPage = Math.Clamp(page, 0, maxPage - 1) + 1;
        return "(" +
            currentPage.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            "/" +
            maxPage.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            " 页)";
    }

    public static bool TryBuildPageTextLine(int page, int itemCount, int windowLeft, int windowTop, out LegacyMallPageTextLine line)
    {
        string text = FormatPageText(page, itemCount);
        if (text.Length == 0)
        {
            line = default;
            return false;
        }

        line = new LegacyMallPageTextLine(
            text,
            windowLeft + PageTextX,
            windowTop + PageTextY,
            PageTextForegroundTColor,
            PageTextBackgroundTColor,
            PageTextDrawMode);
        return true;
    }

    public static int GetMainItemIndex(int page, int column, int row) =>
        Math.Max(0, page) * MainGridPageSize + column + (row * MainGridColumns);

    public static int GetHotItemIndex(int column, int row) =>
        column + (row * HotGridColumns);

    public static bool TryHitMainGridLocal(float localX, float localY, int itemClass, int page, out LegacyMallGridHit hit)
    {
        hit = default;

        if (localX < MainGridX ||
            localY < MainGridY ||
            localX >= MainGridX + MainGridWidth ||
            localY >= MainGridY + MainGridHeight)
        {
            return false;
        }

        int column = (int)((localX - MainGridX) / MainCellWidth);
        int row = (int)((localY - MainGridY) / MainCellHeight);
        int normalizedClass = Math.Clamp(itemClass, 0, 4);
        int itemIndex = GetMainItemIndex(page, column, row);
        bool visibleCell = column >= 0 &&
            column < MainGridColumns &&
            row >= 0 &&
            row < MainGridRows;

        hit = new LegacyMallGridHit(
            LegacyMallGridKind.Main,
            column,
            row,
            normalizedClass,
            itemIndex,
            visibleCell);
        return true;
    }

    public static bool TryHitHotGridLocal(float localX, float localY, out LegacyMallGridHit hit)
    {
        hit = default;

        if (localX < HotGridX ||
            localY < HotGridY ||
            localX >= HotGridX + HotGridWidth ||
            localY >= HotGridY + HotGridHeight)
        {
            return false;
        }

        int column = (int)((localX - HotGridX) / HotCellWidth);
        int row = (int)((localY - HotGridY) / HotCellHeight);
        int itemIndex = GetHotItemIndex(column, row);
        bool visibleCell = column >= 0 &&
            column < HotGridColumns &&
            row >= 0 &&
            row < HotGridRows;

        hit = new LegacyMallGridHit(
            LegacyMallGridKind.Hot,
            column,
            row,
            5,
            itemIndex,
            visibleCell);
        return true;
    }

    public static bool ShouldTriggerCapturedGrid(LegacyMallGridHit captured, LegacyMallGridHit released) =>
        captured.Kind == released.Kind &&
        captured.Column == released.Column &&
        captured.Row == released.Row &&
        captured.ItemClass == released.ItemClass &&
        captured.ItemIndex == released.ItemIndex;

    public static bool ShouldCaptureGridMouseButton(bool left, bool right) => left || right;

    public const bool GridHasMouseMoveHandler = false;
    public const bool GridHasDoubleClickHandler = false;
    public const bool GridUsesMouseWheel = false;

    public static LegacyMallGridItemLayout BuildMainItemLayout(int column, int row, int imageWidth, int imageHeight)
    {
        int cellX = MainGridX + (column * MainCellWidth);
        int cellY = MainGridY + (row * MainCellHeight);
        int centeredX = (MainCellWidth - Math.Max(0, imageWidth)) / 2;
        int centeredY = (MainCellHeight - Math.Max(0, imageHeight)) / 2;

        return new LegacyMallGridItemLayout(
            cellX,
            cellY,
            MainCellWidth,
            MainCellHeight,
            IconX: cellX + centeredX - 1 - 62,
            IconY: cellY + centeredY + 1,
            TextX: cellX + centeredX + 44 - 62,
            TextY: cellY + centeredY - 6);
    }

    public static LegacyMallGridItemLayout BuildHotItemLayout(int column, int row, int imageWidth, int imageHeight)
    {
        int cellX = HotGridX + (column * HotCellWidth);
        int cellY = HotGridY + (row * HotCellHeight);
        int centeredX = (HotCellWidth - Math.Max(0, imageWidth)) / 2;
        int centeredY = (HotCellHeight - Math.Max(0, imageHeight)) / 2;

        return new LegacyMallGridItemLayout(
            cellX,
            cellY,
            HotCellWidth,
            HotCellHeight,
            IconX: cellX + centeredX + 12,
            IconY: cellY + centeredY - 16,
            TextX: cellX + centeredX + 44 - 65,
            TextY: cellY + centeredY + 17);
    }

    public static LegacyMallExplainText SplitExplain(string? explain)
    {
        string text = explain ?? string.Empty;
        int firstSeparator = text.IndexOf('|');
        if (firstSeparator < 0)
            return new LegacyMallExplainText(text, Array.Empty<string>());

        string summary = text[..firstSeparator];
        var details = new List<string>(4);
        int start = firstSeparator + 1;
        while (start <= text.Length)
        {
            int separator = text.IndexOf('|', start);
            string part = separator < 0 ? text[start..] : text[start..separator];
            if (part.Length == 0)
                break;

            details.Add(part);
            if (separator < 0)
                break;

            start = separator + 1;
        }

        return new LegacyMallExplainText(summary, details);
    }

    public static string FormatPrice(uint price, int sellType) =>
        price.ToString(System.Globalization.CultureInfo.InvariantCulture) + (sellType == 0 ? "元宝" : "金币");

    public static int GetEffectImageIndex(bool hasSelectedItem, int effectFrame, int maxFrame, int currentFrame) =>
        !hasSelectedItem || effectFrame == 0 || maxFrame <= 1
            ? EmptyEffectImageIndex
            : currentFrame;

    public static bool ShouldAdvanceEffect(long nowMs, long lastTickMs) =>
        nowMs - lastTickMs > EffectAdvanceMs;

    public static int AdvanceEffectFrame(int currentFrame, int effectFrame, int maxFrame)
    {
        if (effectFrame == 0 || maxFrame <= 1)
            return effectFrame;

        int next = currentFrame + 1;
        return next - effectFrame >= maxFrame ? effectFrame : next;
    }
}
