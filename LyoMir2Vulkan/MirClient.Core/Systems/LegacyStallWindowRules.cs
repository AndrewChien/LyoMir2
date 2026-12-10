using System.Globalization;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyStallWindowButton
{
    None = 0,
    OwnOpen = 1,
    OwnCancel = 2,
    OwnClose = 3,
    UserBuy = 4,
    UserClose = 5
}

public enum LegacyStallPriceButton
{
    None = 0,
    GoldPage = 1,
    YbPage = 2,
    Ok = 3,
    Cancel = 4,
    Close = 5
}

public readonly record struct LegacyStallGridHit(int Col, int Row, int Index, bool VisibleSlot);

public readonly record struct LegacyStallRect(int Left, int Top, int Width, int Height);

public readonly record struct LegacyStallIconRect(int Left, int Top, int Width, int Height);

public static class LegacyStallWindowRules
{
    public const int StallWindowImageIndex = 80;
    public const int StallWindowLeft = 100;
    public const int OwnStallWindowTop = 160;
    public const int UserStallWindowTop = 280;

    public const int NameEditLeft = 30;
    public const int NameEditTop = 36;
    public const int NameEditWidth = 181;
    public const int NameEditHeight = 16;
    public const int NameEditMaxGbkBytes = 28;

    public const int GridLeft = 28;
    public const int GridTop = 55;
    public const int GridCols = 5;
    public const int GridRows = 2;
    public const int GridColWidth = 38;
    public const int GridRowHeight = 35;
    public const int GridControlWidth = (GridColWidth * GridCols) + 2;
    public const int GridControlHeight = (GridRowHeight * GridRows) + 2;
    public const int GridTooltipRowStride = 36;
    public const string StallGoldPriceColor = "$FF00";
    public const string StallYbPriceColor = "clYellow";

    public const int OwnOpenButtonLeft = 47;
    public const int OwnCancelButtonLeft = 126;
    public const int UserBuyButtonLeft = 120;
    public const int StallButtonTop = 143;
    public const int StallButtonImageIndex = 275;
    public const int StallButtonDownImageIndex = 276;
    public const int StallCloseButtonLeft = 239;
    public const int StallCloseButtonTop = 1;
    public const int StallCloseButtonImageIndex = 64;

    public const int PriceWindowImageIndex = 81;
    public const int PriceWindowLayoutWidth = 324;
    public const int PriceWindowViewportBottomReserve = 40;
    public const int PricePageNormalImageIndex = 82;
    public const int PricePageActiveImageIndex = 83;
    public const int PriceGoldPageLeft = 10;
    public const int PriceYbPageLeft = 110;
    public const int PricePageTop = 15;
    public const int PriceButtonImageIndex = 277;
    public const int PriceButtonDownImageIndex = 278;
    public const int PriceOkButtonLeft = 180;
    public const int PriceCancelButtonLeft = 232;
    public const int PriceButtonTop = 106;
    public const int PriceCloseButtonImageIndex = 46;
    public const int PriceCloseButtonDownImageIndex = 47;
    public const int PriceCloseButtonLeft = 302;
    public const int PriceCloseButtonTop = 1;
    public const int PriceInputLeft = 128;
    public const int PriceInputTop = 80;
    public const int PriceInputWidth = 151;
    public const int PriceInputHeight = 16;
    public const int PriceItemNameLeft = 36;
    public const int PriceItemNameTop = 60;
    public const int PriceRangeTextLeft = 126;
    public const int PriceRangeTextTop = 60;
    public const int PricePromptLeft = 36;
    public const int PricePromptTop = 80;
    public const int ButtonClickInvMs = 150;
    public const bool OwnModernPanelFallbackEnabled = false;
    public const bool UserModernPanelFallbackEnabled = false;

    public static bool ShouldDrawOwnModernPanelFallback() =>
        OwnModernPanelFallbackEnabled;

    public static bool ShouldHitTestOwnModernPanelFallback() =>
        OwnModernPanelFallbackEnabled;

    public static bool ShouldDrawUserModernPanelFallback() =>
        UserModernPanelFallbackEnabled;

    public static bool ShouldHitTestUserModernPanelFallback() =>
        UserModernPanelFallbackEnabled;

    public static bool TryHitGridLocal(float localX, float localY, out LegacyStallGridHit hit)
    {
        hit = default;

        if (localX < GridLeft ||
            localX >= GridLeft + GridControlWidth ||
            localY < GridTop ||
            localY >= GridTop + GridControlHeight)
        {
            return false;
        }

        int col = (int)MathF.Floor((localX - GridLeft) / GridColWidth);
        int row = (int)MathF.Floor((localY - GridTop) / GridRowHeight);
        int index = col + (row * GridCols);
        bool visibleSlot = (uint)col < GridCols && (uint)row < GridRows;
        hit = new LegacyStallGridHit(col, row, index, visibleSlot);
        return true;
    }

    public static bool IsSameVisibleGridCell(LegacyStallGridHit mouseDown, LegacyStallGridHit mouseUp) =>
        mouseDown.VisibleSlot &&
        mouseUp.VisibleSlot &&
        mouseDown.Index == mouseUp.Index;

    public static LegacyStallRect GetGridSlotRect(int ownerLeft, int ownerTop, int index)
    {
        int row = index / GridCols;
        int col = index % GridCols;
        return new LegacyStallRect(
            ownerLeft + GridLeft + (col * GridColWidth),
            ownerTop + GridTop + (row * GridRowHeight),
            GridColWidth,
            GridRowHeight);
    }

    public static LegacyStallIconRect GetLegacyIconRect(int slotLeft, int slotTop, int textureWidth, int textureHeight)
    {
        int left = slotLeft + ((GridColWidth - textureWidth) / 2) - 1;
        int top = slotTop + ((GridRowHeight - textureHeight) / 2) + 1;
        return new LegacyStallIconRect(left, top, textureWidth, textureHeight);
    }

    public static (int X, int Y) GetTooltipAnchor(int ownerLeft, int ownerTop, int col, int row) =>
        (ownerLeft + GridLeft + (col * GridColWidth),
         ownerTop + GridTop + ((row + 1) * GridTooltipRowStride));

    public static bool ShouldShowStallTooltip(ClientItem item, bool movingItemHasLegacyName) =>
        !movingItemHasLegacyName && LegacyStallItemRules.HasLegacyItemName(item);

    public static bool ShouldShowOwnStallTooltip(ClientItem item, bool movingItemHasLegacyName) =>
        ShouldShowStallTooltip(item, movingItemHasLegacyName);

    public static bool ShouldShowUserStallTooltip(ClientItem item, bool movingItemHasLegacyName) =>
        ShouldShowStallTooltip(item, movingItemHasLegacyName);

    public static string FormatOwnStallPriceHintLine(byte goldType, int price) => goldType switch
    {
        4 => $"<售价: {FormatLegacyGold(price)}金币|c={StallGoldPriceColor}>",
        5 => $"<售价: {FormatLegacyGold(price)}元宝|C={StallYbPriceColor}>",
        _ => string.Empty
    };

    public static string AppendOwnStallPriceHintLine(string itemHint, StallSlot slot)
    {
        string priceLine = FormatOwnStallPriceHintLine(slot.GoldType, slot.Price);
        if (string.IsNullOrWhiteSpace(priceLine))
            return itemHint;

        if (string.IsNullOrWhiteSpace(itemHint))
            return priceLine;

        return $"{itemHint}\n{priceLine}";
    }

    public static string FormatUserStallPriceHintLine(byte needIdentify, int price) => needIdentify switch
    {
        4 => $"<售价: {FormatLegacyGold(price)}金币|c={StallGoldPriceColor}>",
        5 => $"<售价: {FormatLegacyGold(price)}元宝|c={StallYbPriceColor}>",
        _ => string.Empty
    };

    public static string AppendUserStallPriceHintLine(string itemHint, ClientItem item)
    {
        string priceLine = FormatUserStallPriceHintLine(item.S.NeedIdentify, item.S.Price);
        if (string.IsNullOrWhiteSpace(priceLine))
            return itemHint;

        if (string.IsNullOrWhiteSpace(itemHint))
            return priceLine;

        return $"{itemHint}\n{priceLine}";
    }

    public static (int X, int Y) GetStallButtonOffset(LegacyStallWindowButton button) => button switch
    {
        LegacyStallWindowButton.OwnOpen => (OwnOpenButtonLeft, StallButtonTop),
        LegacyStallWindowButton.OwnCancel => (OwnCancelButtonLeft, StallButtonTop),
        LegacyStallWindowButton.OwnClose or LegacyStallWindowButton.UserClose => (StallCloseButtonLeft, StallCloseButtonTop),
        LegacyStallWindowButton.UserBuy => (UserBuyButtonLeft, StallButtonTop),
        _ => (0, 0)
    };

    public static int GetStallButtonImageIndex(LegacyStallWindowButton button) => button switch
    {
        LegacyStallWindowButton.OwnOpen or LegacyStallWindowButton.OwnCancel or LegacyStallWindowButton.UserBuy => StallButtonImageIndex,
        LegacyStallWindowButton.OwnClose or LegacyStallWindowButton.UserClose => StallCloseButtonImageIndex,
        _ => -1
    };

    public static int GetStallButtonDownImageIndex(LegacyStallWindowButton button) => button switch
    {
        LegacyStallWindowButton.OwnOpen or LegacyStallWindowButton.OwnCancel or LegacyStallWindowButton.UserBuy => StallButtonDownImageIndex,
        LegacyStallWindowButton.OwnClose or LegacyStallWindowButton.UserClose => StallCloseButtonImageIndex,
        _ => -1
    };

    public static (int X, int Y) GetPriceButtonOffset(LegacyStallPriceButton button) => button switch
    {
        LegacyStallPriceButton.GoldPage => (PriceGoldPageLeft, PricePageTop),
        LegacyStallPriceButton.YbPage => (PriceYbPageLeft, PricePageTop),
        LegacyStallPriceButton.Ok => (PriceOkButtonLeft, PriceButtonTop),
        LegacyStallPriceButton.Cancel => (PriceCancelButtonLeft, PriceButtonTop),
        LegacyStallPriceButton.Close => (PriceCloseButtonLeft, PriceCloseButtonTop),
        _ => (0, 0)
    };

    public static int GetPriceButtonImageIndex(LegacyStallPriceButton button, bool active = false) => button switch
    {
        LegacyStallPriceButton.GoldPage or LegacyStallPriceButton.YbPage => active ? PricePageActiveImageIndex : PricePageNormalImageIndex,
        LegacyStallPriceButton.Ok or LegacyStallPriceButton.Cancel => PriceButtonImageIndex,
        LegacyStallPriceButton.Close => PriceCloseButtonImageIndex,
        _ => -1
    };

    public static int GetPriceButtonDownImageIndex(LegacyStallPriceButton button, bool active = false) => button switch
    {
        LegacyStallPriceButton.GoldPage or LegacyStallPriceButton.YbPage => GetPriceButtonImageIndex(button, active),
        LegacyStallPriceButton.Ok or LegacyStallPriceButton.Cancel => PriceButtonDownImageIndex,
        LegacyStallPriceButton.Close => PriceCloseButtonDownImageIndex,
        _ => -1
    };

    public static string GetDefaultStallName(string? characterName) =>
        $"[{(characterName ?? string.Empty).Trim()}]的摊位";

    public static byte NormalizeOpenDirection(byte dir) => dir switch
    {
        0 or 1 => 1,
        2 or 3 => 3,
        4 or 5 => 5,
        6 or 7 => 7,
        _ => dir
    };

    private static string FormatLegacyGold(int gold) =>
        gold.ToString("N0", CultureInfo.InvariantCulture);
}
