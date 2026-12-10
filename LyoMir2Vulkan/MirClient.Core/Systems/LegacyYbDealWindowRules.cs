using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyYbDealWindowButton
{
    None = 0,
    Buy = 1,
    Cancel = 2,
    CancelSell = 3,
    Close = 4
}

public readonly record struct LegacyYbDealWindowButtonLayout(
    LegacyYbDealWindowButton Button,
    int Left,
    int Top,
    int NormalImageIndex,
    int DownImageIndex,
    bool UsesWMain3,
    bool DrawNormal,
    bool DrawDown);

public static class LegacyYbDealWindowRules
{
    public const int WindowImageIndex = 277;
    public const int WindowLeft = 0;
    public const int WindowTop = 176;

    public const int CloseButtonImageIndex = 64;
    public const int BuyButtonImageIndex = 247;
    public const int BuyButtonDownImageIndex = 248;
    public const int CancelButtonImageIndex = 249;
    public const int CancelButtonDownImageIndex = 250;
    public const int CancelSellButtonImageIndex = 251;
    public const int CancelSellButtonDownImageIndex = 252;

    public const int CloseButtonLeft = 291;
    public const int CloseButtonTop = 0;
    public const int BuyButtonLeft = 35;
    public const int BuyButtonTop = 182;
    public const int CancelButtonLeft = 115;
    public const int CancelButtonTop = 182;
    public const int CancelSellButtonLeft = 195;
    public const int CancelSellButtonTop = 182;

    public const int TextLabelLeft = 20;
    public const int TextValueLeft = 80;
    public const int ItemListLeft = 180;
    public const int TitleTop = 12;
    public const int RowHeight = 20;
    public const int VisibleItemCount = 10;
    public const int ItemHitRightInclusive = 280;
    public const int ItemHitWidth = ItemHitRightInclusive - ItemListLeft + 1;
    public const int ItemHitHeight = 20;
    public const int ItemHitTopAdjust = 0;
    public const int ItemTooltipLeft = 270;
    public const string ActivePostStateText = "正常";
    public const string ExpiredPostStateText = "过期";

    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const long ActionSendCooldownMs = 0;
    public const bool ActionRequiresVisibleWindow = true;
    public const bool ActionRequiresCurrentMerchant = false;

    public static bool TryGetButtonLayout(LegacyYbDealWindowButton button, out LegacyYbDealWindowButtonLayout layout)
    {
        layout = button switch
        {
            LegacyYbDealWindowButton.Buy => new LegacyYbDealWindowButtonLayout(
                button,
                BuyButtonLeft,
                BuyButtonTop,
                BuyButtonImageIndex,
                BuyButtonDownImageIndex,
                UsesWMain3: true,
                DrawNormal: true,
                DrawDown: true),
            LegacyYbDealWindowButton.Cancel => new LegacyYbDealWindowButtonLayout(
                button,
                CancelButtonLeft,
                CancelButtonTop,
                CancelButtonImageIndex,
                CancelButtonDownImageIndex,
                UsesWMain3: true,
                DrawNormal: true,
                DrawDown: true),
            LegacyYbDealWindowButton.CancelSell => new LegacyYbDealWindowButtonLayout(
                button,
                CancelSellButtonLeft,
                CancelSellButtonTop,
                CancelSellButtonImageIndex,
                CancelSellButtonDownImageIndex,
                UsesWMain3: true,
                DrawNormal: true,
                DrawDown: true),
            LegacyYbDealWindowButton.Close => new LegacyYbDealWindowButtonLayout(
                button,
                CloseButtonLeft,
                CloseButtonTop,
                CloseButtonImageIndex,
                CloseButtonImageIndex,
                UsesWMain3: false,
                DrawNormal: false,
                DrawDown: true),
            _ => default
        };

        return button is LegacyYbDealWindowButton.Buy or
            LegacyYbDealWindowButton.Cancel or
            LegacyYbDealWindowButton.CancelSell or
            LegacyYbDealWindowButton.Close;
    }

    public static int GetButtonImageIndex(LegacyYbDealWindowButton button, bool down)
    {
        return TryGetButtonLayout(button, out LegacyYbDealWindowButtonLayout layout)
            ? (down ? layout.DownImageIndex : layout.NormalImageIndex)
            : -1;
    }

    public static bool ShouldDrawButtonImage(LegacyYbDealWindowButton button, bool down)
    {
        return TryGetButtonLayout(button, out LegacyYbDealWindowButtonLayout layout) &&
               (down ? layout.DrawDown : layout.DrawNormal);
    }

    public static bool IsButtonOpaqueHit(LegacyYbDealWindowButton button, IMirLegacyHitMask? hitMask, int localX, int localY)
    {
        if (!TryGetButtonLayout(button, out _) || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }

    public static int GetItemTextTop(int index) => TitleTop + (RowHeight * (index + 1));

    public static (int X, int Y) GetItemTooltipAnchor(int windowLeft, int windowTop, int index) =>
        (windowLeft + ItemTooltipLeft, windowTop + GetItemTextTop(index));

    public static bool TryGetItemHoverIndex(int localX, int localY, out int index)
    {
        index = -1;

        if (localX < ItemListLeft || localX > ItemHitRightInclusive || localY < GetItemTextTop(0))
            return false;

        int candidate = (localY - GetItemTextTop(0)) / RowHeight;
        if ((uint)candidate >= VisibleItemCount)
            return false;

        index = candidate;
        return true;
    }

    public static bool ShouldShowItemTooltip(string? itemName, int makeIndex) =>
        !string.IsNullOrWhiteSpace(itemName) && makeIndex != 1;

    public static string GetPostStateText(int postPrice) =>
        postPrice > 9999 ? ExpiredPostStateText : ActivePostStateText;
}
