using System.Globalization;
using MirClient.Core.LegacyUi;
using MirClient.Core.Client;

namespace MirClient.Core.Systems;

public enum LegacyMerchantSellDialogButton
{
    None = 0,
    Ok = 1,
    Close = 2
}

public readonly record struct LegacyMerchantSellDialogImageDraw(
    LegacyMerchantSellDialogButton Button,
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyMerchantSellDialogTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacyMerchantSellDialogRules
{
    public const int DialogImageIndex = 392;
    public const int DialogLeft = 260;
    public const int DialogTop = 176;
    public const int OkButtonImageIndex = 393;
    public const int CloseButtonImageIndex = 64;
    public const int OkButtonLeft = 85;
    public const int OkButtonTop = 150;
    public const int CloseButtonLeft = 115;
    public const int CloseButtonTop = 0;
    public const int SpotLeft = 27;
    public const int SpotTop = 67;
    public const int SpotWidth = 61;
    public const int SpotHeight = 52;
    public const int ActionTextLeft = 8;
    public const int ActionTextTop = 6;
    public const int SpotCountTextOffsetX = 21;
    public const int SpotCountTextOffsetY = 15;
    public const int ActionTextTColor = LegacyTextRenderingRules.ClWhite;
    public const int SpotCountTextTColor = LegacyTextRenderingRules.ClSilver;
    public const int TextBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode ActionTextDrawMode = LegacyTextDrawMode.Plain;
    public const LegacyTextDrawMode SpotCountTextDrawMode = LegacyTextDrawMode.BoldOutline;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;

    public static int GetButtonImageIndex(LegacyMerchantSellDialogButton button) => button switch
    {
        LegacyMerchantSellDialogButton.Ok => OkButtonImageIndex,
        LegacyMerchantSellDialogButton.Close => CloseButtonImageIndex,
        _ => -1
    };

    public static int GetButtonDrawImageIndex(LegacyMerchantSellDialogButton button, bool downed)
    {
        _ = downed;
        return GetButtonImageIndex(button);
    }

    public static (int X, int Y) GetButtonOffset(LegacyMerchantSellDialogButton button) => button switch
    {
        LegacyMerchantSellDialogButton.Ok => (OkButtonLeft, OkButtonTop),
        LegacyMerchantSellDialogButton.Close => (CloseButtonLeft, CloseButtonTop),
        _ => (0, 0)
    };

    public static LegacyMerchantSellDialogImageDraw[] BuildImageDrawSequence(bool okDowned, bool closeDowned) =>
    [
        new(LegacyMerchantSellDialogButton.None, DialogImageIndex, 0, 0),
        new(LegacyMerchantSellDialogButton.Ok, GetButtonDrawImageIndex(LegacyMerchantSellDialogButton.Ok, okDowned), OkButtonLeft, OkButtonTop),
        new(LegacyMerchantSellDialogButton.Close, GetButtonDrawImageIndex(LegacyMerchantSellDialogButton.Close, closeDowned), CloseButtonLeft, CloseButtonTop)
    ];

    public static string BuildActionText(FState.SpotDlgMode mode, string? status, string? itemDialogPrompt = null)
    {
        string value = status ?? string.Empty;
        return mode switch
        {
            FState.SpotDlgMode.Sell => "出售: " + value,
            FState.SpotDlgMode.Repair => "修理: " + value,
            FState.SpotDlgMode.Storage => "   保管物品" + value,
            FState.SpotDlgMode.MaketSell => "   寄售物品" + value,
            FState.SpotDlgMode.ItemDlg => itemDialogPrompt ?? string.Empty,
            FState.SpotDlgMode.BindItem => "   绑定装备" + value,
            FState.SpotDlgMode.UnBindItem => "   解除绑定装备" + value,
            FState.SpotDlgMode.ExchangeBook => string.IsNullOrEmpty(value) ? "请放上装备" : value,
            _ => value
        };
    }

    public static LegacyMerchantSellDialogTextLine? BuildActionTextLine(
        FState.SpotDlgMode mode,
        string? status,
        int panelX,
        int panelY,
        string? itemDialogPrompt = null)
    {
        string text = BuildActionText(mode, status, itemDialogPrompt);
        return BuildActionTextLine(text, panelX, panelY);
    }

    public static LegacyMerchantSellDialogTextLine? BuildActionTextLine(
        string? text,
        int panelX,
        int panelY)
    {
        if (string.IsNullOrEmpty(text))
            return null;

        return new LegacyMerchantSellDialogTextLine(
            text,
            panelX + ActionTextLeft,
            panelY + ActionTextTop,
            ActionTextTColor,
            TextBackgroundTColor,
            ActionTextDrawMode);
    }

    public static LegacyMerchantSellDialogTextLine? BuildSpotCountTextLine(
        int panelX,
        int panelY,
        int iconWidth,
        int iconHeight,
        ushort count)
    {
        if (iconWidth <= 0 || iconHeight <= 0 || count == 0)
            return null;

        int iconX = SpotLeft + ((SpotWidth - iconWidth) / 2);
        int iconY = SpotTop + ((SpotHeight - iconHeight) / 2);
        return new LegacyMerchantSellDialogTextLine(
            count.ToString(CultureInfo.InvariantCulture),
            panelX + iconX + SpotCountTextOffsetX,
            panelY + iconY + SpotCountTextOffsetY,
            SpotCountTextTColor,
            TextBackgroundTColor,
            SpotCountTextDrawMode);
    }

    public static bool IsButtonOpaqueHit(
        LegacyMerchantSellDialogButton button,
        IMirLegacyHitMask? hitMask,
        int localX,
        int localY)
    {
        if (button == LegacyMerchantSellDialogButton.None || GetButtonImageIndex(button) < 0 || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }
}
