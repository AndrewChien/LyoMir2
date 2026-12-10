using System.Globalization;
using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyDealWindowImagePart
{
    RemoteBackground = 0,
    RemoteGoldButton = 1,
    LocalBackground = 2,
    LocalGoldButton = 3,
    LocalEndButton = 4,
    LocalCloseButton = 5
}

public readonly record struct LegacyDealWindowImageDraw(
    LegacyDealWindowImagePart Part,
    int ImageIndex,
    int X,
    int Y,
    bool ShouldDraw);

public readonly record struct LegacyDealWindowPanelRect(
    int Left,
    int Top,
    int Width,
    int Height);

public readonly record struct LegacyDealWindowItemSlotRect(
    int Left,
    int Top,
    int Width,
    int Height);

public readonly record struct LegacyDealWindowTextAnchor(
    int X,
    int Y);

public enum LegacyDealWindowTextPart
{
    RemoteGold = 0,
    LocalGold = 1,
    RemoteName = 2,
    LocalName = 3
}

public readonly record struct LegacyDealWindowTextDraw(
    LegacyDealWindowTextPart Part,
    string Text,
    float X,
    int Y,
    int ForegroundTColor);

public readonly record struct LegacyDealWindowItemCountTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public enum LegacyDealWindowButton
{
    None = 0,
    Gold = 1,
    End = 2,
    Cancel = 3
}

public readonly record struct LegacyDealWindowButtonLayout(
    LegacyDealWindowButton Button,
    int Left,
    int Top,
    int ImageIndex);

public enum LegacyDealWindowServerCloseReason
{
    Cancel = 0,
    Success = 1
}

public readonly record struct LegacyDealWindowServerCloseDecision(
    bool RestoreLocalOfferItemsAndGold,
    bool RestorePendingItem,
    bool ClearPending,
    bool CloseWindow);

public static class LegacyDealWindowRules
{
    public const int BagGoldMovingIndex = LegacyMovingItemRules.BagGoldMovingIndex;
    public const int DealGoldMovingIndex = LegacyMovingItemRules.DealGoldMovingIndex;
    public const string DefaultGoldName = "金币";
    public const string GoldPromptTitle = "交易";
    public const LegacyDMessageDialogSize GoldPromptDialogSize = LegacyDMessageDialogSize.Normal;
    public const LegacyDMessageButtonSet GoldPromptButtonSet = LegacyDMessageButtonSet.Ok;
    public const bool GoldPromptShowsEdit = true;
    public const bool GoldPromptNumberOnly = false;
    public const string OverlapAddPromptTitle = "交易";
    public const int RemotePanelImageIndex = 390;
    public const int LocalPanelImageIndex = 389;
    public const int GoldButtonImageIndex = 28;
    public const int EndButtonImageIndex = 391;
    public const int CloseButtonImageIndex = 64;
    public const int WindowLeftOffset = 336;
    public const int PanelOverlapTop = 15;
    public const int GoldButtonLeft = 11;
    public const int GoldButtonTop = 137;
    public const int EndButtonLeft = 155;
    public const int EndButtonTop = 128;
    public const int CloseButtonLeft = 220;
    public const int CloseButtonTop = 42;
    public const int GoldTextLeft = 64;
    public const int GoldTextTop = 131;
    public const int NameCenterLeft = 112;
    public const int NameTop = 6;
    public const int TextTColor = LegacyTextRenderingRules.ClWhite;
    public const int ItemCountRightOffsetFromSlotLeft = 33;
    public const int ItemCountTopOffsetFromSlotTop = 20;
    public const int ItemCountForegroundTColor = LegacyTextRenderingRules.ClSilver;
    public const int ItemCountBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode ItemCountDrawMode = LegacyTextDrawMode.BoldOutline;
    public const long ActionBlockMs = 4000;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const int MoneySoundId = 106;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;
    public const int LocalShape190ShineIntervalMs = 60;
    public const int RemoteShape190ShineIntervalMs = 100;
    public const int AddItemOverlapFailChatForegroundTColor = LegacyTextRenderingRules.ClWhite;
    public const int AddItemOverlapFailChatBackgroundTColor = LegacyTextRenderingRules.ClRed;
    public const string AddItemOverlapFailChatPrefix = "重叠失败,物品最高数量是 ";
    public const bool ModernPanelFallbackEnabled = false;

    public static bool ShouldDrawModernPanelFallback() =>
        ModernPanelFallbackEnabled;

    public static bool ShouldHitTestModernPanelFallback() =>
        ModernPanelFallbackEnabled;

    public static int GetButtonImageIndex(LegacyDealWindowImagePart part) => part switch
    {
        LegacyDealWindowImagePart.RemoteBackground => RemotePanelImageIndex,
        LegacyDealWindowImagePart.LocalBackground => LocalPanelImageIndex,
        LegacyDealWindowImagePart.RemoteGoldButton => GoldButtonImageIndex,
        LegacyDealWindowImagePart.LocalGoldButton => GoldButtonImageIndex,
        LegacyDealWindowImagePart.LocalEndButton => EndButtonImageIndex,
        LegacyDealWindowImagePart.LocalCloseButton => CloseButtonImageIndex,
        _ => -1
    };

    public static (int X, int Y) GetButtonOffset(LegacyDealWindowImagePart part) => part switch
    {
        LegacyDealWindowImagePart.RemoteBackground => (0, 0),
        LegacyDealWindowImagePart.LocalBackground => (0, 0),
        LegacyDealWindowImagePart.RemoteGoldButton => (GoldButtonLeft, GoldButtonTop),
        LegacyDealWindowImagePart.LocalGoldButton => (GoldButtonLeft, GoldButtonTop),
        LegacyDealWindowImagePart.LocalEndButton => (EndButtonLeft, EndButtonTop),
        LegacyDealWindowImagePart.LocalCloseButton => (CloseButtonLeft, CloseButtonTop),
        _ => (0, 0)
    };

    public static float GetNameTextX(int ownerLeft, float halfTextWidth) =>
        ownerLeft + NameCenterLeft - halfTextWidth;

    public static float GetNameTextX(int ownerLeft, string? name) =>
        ownerLeft + NameCenterLeft - (MeasureFontManagerDefaultTextWidth(name) / 2f);

    public static int MeasureFontManagerDefaultTextWidth(string? text)
    {
        string safeText = text ?? string.Empty;
        int legacyAnsiLength = MirLegacyAnsiText.ByteCount(safeText);
        return LegacyTextRenderingRules.MeasureTextWidthA(
            safeText,
            bold: false,
            fontSize: LegacyTextRenderingRules.DefaultFontSize,
            fallbackMeasureTextWidth: static value => MirLegacyAnsiText.ByteCount(value) * LegacyTextRenderingRules.TextWidthAPlainCharWidth,
            legacyAnsiLength: legacyAnsiLength);
    }

    public static bool ShouldDrawItemCount(int overlap) =>
        overlap > 0;

    public static LegacyDealWindowItemCountTextLine? BuildItemCountTextLine(
        LegacyDealWindowItemSlotRect slot,
        int overlap,
        int dura)
    {
        if (!ShouldDrawItemCount(overlap))
            return null;

        string text = Math.Max(0, dura).ToString(CultureInfo.InvariantCulture);
        int textWidth = MeasureFontManagerDefaultTextWidth(text);
        return new LegacyDealWindowItemCountTextLine(
            text,
            slot.Left + ItemCountRightOffsetFromSlotLeft - textWidth,
            slot.Top + ItemCountTopOffsetFromSlotTop,
            ItemCountForegroundTColor,
            ItemCountBackgroundTColor,
            ItemCountDrawMode);
    }

    public static int GetNameTextY(int ownerTop) =>
        ownerTop + NameTop;

    public static int GetGoldTextX(int ownerLeft) =>
        ownerLeft + GoldTextLeft;

    public static int GetGoldTextY(int ownerTop) =>
        ownerTop + GoldTextTop;

    public static string FormatGold(int gold) =>
        gold.ToString("N0", CultureInfo.InvariantCulture);

    public static string ResolveRemoteDealName(string? dealWho) =>
        string.IsNullOrWhiteSpace(dealWho) ? "?" : dealWho.Trim();

    public static string ResolveLocalDealName(string? selfUserName, string? selectedCharacterName)
    {
        if (!string.IsNullOrWhiteSpace(selfUserName))
            return selfUserName.Trim();

        return string.IsNullOrWhiteSpace(selectedCharacterName) ? string.Empty : selectedCharacterName.Trim();
    }

    public static LegacyDealWindowTextDraw[] BuildTextDrawPlan(
        LegacyDealWindowPanelRect remotePanel,
        LegacyDealWindowPanelRect localPanel,
        int remoteGold,
        int localGold,
        string? remoteName,
        string? localName)
    {
        var draws = new List<LegacyDealWindowTextDraw>(4)
        {
            new(
                LegacyDealWindowTextPart.RemoteGold,
                FormatGold(remoteGold),
                GetGoldTextX(remotePanel.Left),
                GetGoldTextY(remotePanel.Top),
                TextTColor),
            new(
                LegacyDealWindowTextPart.LocalGold,
                FormatGold(localGold),
                GetGoldTextX(localPanel.Left),
                GetGoldTextY(localPanel.Top),
                TextTColor)
        };

        AddName(draws, LegacyDealWindowTextPart.RemoteName, remotePanel, remoteName);
        AddName(draws, LegacyDealWindowTextPart.LocalName, localPanel, localName);
        return draws.ToArray();
    }

    private static void AddName(
        List<LegacyDealWindowTextDraw> draws,
        LegacyDealWindowTextPart part,
        LegacyDealWindowPanelRect owner,
        string? name)
    {
        string text = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
        if (text.Length == 0)
            return;

        draws.Add(new LegacyDealWindowTextDraw(
            part,
            text,
            GetNameTextX(owner.Left, text),
            GetNameTextY(owner.Top),
            TextTColor));
    }

    public static bool TryGetButtonLayout(LegacyDealWindowButton button, out LegacyDealWindowButtonLayout layout)
    {
        layout = button switch
        {
            LegacyDealWindowButton.Gold => new LegacyDealWindowButtonLayout(button, GoldButtonLeft, GoldButtonTop, GoldButtonImageIndex),
            LegacyDealWindowButton.End => new LegacyDealWindowButtonLayout(button, EndButtonLeft, EndButtonTop, EndButtonImageIndex),
            LegacyDealWindowButton.Cancel => new LegacyDealWindowButtonLayout(button, CloseButtonLeft, CloseButtonTop, CloseButtonImageIndex),
            _ => default
        };

        return button is LegacyDealWindowButton.Gold or LegacyDealWindowButton.End or LegacyDealWindowButton.Cancel;
    }

    public static int GetButtonImageIndex(LegacyDealWindowButton button) =>
        TryGetButtonLayout(button, out LegacyDealWindowButtonLayout layout) ? layout.ImageIndex : -1;

    public static bool IsButtonOpaqueHit(LegacyDealWindowButton button, IMirLegacyHitMask? hitMask, int localX, int localY)
    {
        if (!TryGetButtonLayout(button, out _) || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }

    public static bool ShouldBeginDealGoldDrag(bool dealEnded, bool itemMoving, int currentDealGold) =>
        !dealEnded && !itemMoving && currentDealGold > 0;

    public static bool ShouldSendZeroGold(bool dealEnded, int currentDealGold) =>
        !dealEnded && currentDealGold > 0;

    public static bool IsActionReady(bool dealVisible, bool hasPendingAction, long nowMs, long blockedUntilMs) =>
        dealVisible && !hasPendingAction && nowMs > blockedUntilMs;

    public static bool IsMutationReady(bool dealVisible, bool dealEnded, bool hasPendingAction, long nowMs, long blockedUntilMs) =>
        !dealEnded && IsActionReady(dealVisible, hasPendingAction, nowMs, blockedUntilMs);

    public static bool ShouldEnableLocalMutationControls(bool dealEnded) =>
        !dealEnded;

    public static bool ShouldEnableButton(bool dealEnded, LegacyDealWindowButton button) =>
        button == LegacyDealWindowButton.Cancel || !dealEnded;

    public static long GetActionBlockedUntil(long nowMs) =>
        nowMs > long.MaxValue - ActionBlockMs ? long.MaxValue : nowMs + ActionBlockMs;

    public static long GetActionReleasedBlockedUntil(long nowMs) =>
        nowMs;

    public static bool ShouldReleaseActionOnCounterItemChange(bool dealEnded) =>
        !dealEnded;

    public static bool ShouldAllowDealItemsOnCounterItemChange(bool dealEnded) =>
        !dealEnded;

    public static bool ShouldRestoreMovingDealItemBeforeEnd(bool itemMoving, bool movingFromDeal, int movingItemMakeIndex) =>
        itemMoving && movingFromDeal && movingItemMakeIndex != 0;

    public static int BuildGoldAfterFromPacketWords(ushort param, ushort tag) =>
        unchecked((int)((uint)param | ((uint)tag << 16)));

    public static int GetRemoteGoldChangedSoundId() =>
        MoneySoundId;

    public static int GetGoldDragSoundId() =>
        MoneySoundId;

    public static MirLegacyClickSound GetButtonClickSound(LegacyDealWindowButton button) =>
        button is LegacyDealWindowButton.Gold or LegacyDealWindowButton.End or LegacyDealWindowButton.Cancel
            ? ButtonClickSound
            : MirLegacyClickSound.None;

    public static int GetShape190ShineIntervalMs(bool remote) =>
        remote ? RemoteShape190ShineIntervalMs : LocalShape190ShineIntervalMs;

    public static bool TryGetItemShineRule(
        byte stdMode,
        byte shape,
        byte reserve3,
        bool remote,
        out LegacyItemShineRule rule) =>
        LegacyItemShineRules.TryGetClassicBagItemShineRule(
            stdMode,
            shape,
            reserve3,
            GetShape190ShineIntervalMs(remote),
            out rule);

    public static string BuildAddItemOverlapFailChatMessage(int maxOverlapItem) =>
        AddItemOverlapFailChatPrefix + Math.Max(0, maxOverlapItem).ToString(CultureInfo.InvariantCulture);

    public static LegacyDealWindowServerCloseDecision ResolveServerClose(LegacyDealWindowServerCloseReason reason) =>
        reason switch
        {
            LegacyDealWindowServerCloseReason.Cancel => new LegacyDealWindowServerCloseDecision(
                RestoreLocalOfferItemsAndGold: true,
                RestorePendingItem: true,
                ClearPending: true,
                CloseWindow: true),
            LegacyDealWindowServerCloseReason.Success => new LegacyDealWindowServerCloseDecision(
                RestoreLocalOfferItemsAndGold: false,
                RestorePendingItem: false,
                ClearPending: true,
                CloseWindow: true),
            _ => default
        };

    public static bool IsGoldMovingIndex(int movingIndex) =>
        movingIndex == DealGoldMovingIndex || movingIndex == BagGoldMovingIndex;

    public static bool IsBagGoldMovingIndex(int movingIndex) =>
        movingIndex == BagGoldMovingIndex;

    public static bool IsDealGoldMovingIndex(int movingIndex) =>
        movingIndex == DealGoldMovingIndex;

    public static string BuildGoldPrompt(string? goldName = null)
    {
        string name = string.IsNullOrEmpty(goldName) ? DefaultGoldName : goldName;
        return "请输入" + name + "数量：";
    }

    public static int GetChangeGoldLimit(int bagGold, int currentDealGold)
    {
        long limit = (long)Math.Max(0, bagGold) + Math.Max(0, currentDealGold);
        return limit > int.MaxValue ? int.MaxValue : (int)limit;
    }

    public static bool TryParseChangeGoldInput(
        string? input,
        int bagGold,
        int currentDealGold,
        out int dealGold)
    {
        dealGold = 0;
        string token = ExtractChangeGoldToken(input);
        if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            return false;

        if (parsed <= 0 || parsed > GetChangeGoldLimit(bagGold, currentDealGold))
            return false;

        dealGold = parsed;
        return true;
    }

    public static string ExtractChangeGoldToken(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        int index = 0;
        while (index < input.Length && input[index] == ' ')
            index++;

        if (index >= input.Length)
            return string.Empty;

        int start = index;
        while (index < input.Length && input[index] != ' ')
            index++;

        return input[start..index];
    }

    public static bool ShouldPromptOverlapAddCount(int totalCount) =>
        totalCount > 1;

    public static string BuildOverlapAddPrompt(string? itemName) =>
        "你想放上多少 " + (string.IsNullOrEmpty(itemName) ? string.Empty : itemName) + " ？";

    public static string BuildOverlapAddInitialText(int totalCount) =>
        Math.Max(0, totalCount).ToString(CultureInfo.InvariantCulture);

    public static int ResolveOverlapAddCount(string? input, int totalCount)
    {
        int limit = Math.Max(0, totalCount);
        string token = ExtractChangeGoldToken(input);
        if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            parsed = 0;

        if (parsed <= 0)
            return 0;

        return parsed > limit ? limit : parsed;
    }

    public static int GetWindowLeft(int viewportWidth) =>
        viewportWidth - WindowLeftOffset;

    public static int GetLocalPanelTop(int remotePanelHeight) =>
        remotePanelHeight - PanelOverlapTop;

    public static LegacyDealWindowPanelRect GetRemotePanelRect(int viewportWidth, int remotePanelWidth, int remotePanelHeight) =>
        new(GetWindowLeft(viewportWidth), 0, remotePanelWidth, remotePanelHeight);

    public static LegacyDealWindowPanelRect GetLocalPanelRect(int viewportWidth, int remotePanelHeight, int localPanelWidth, int localPanelHeight) =>
        new(GetWindowLeft(viewportWidth), GetLocalPanelTop(remotePanelHeight), localPanelWidth, localPanelHeight);

    public static LegacyDealWindowItemSlotRect GetItemSlotRect(int ownerLeft, int ownerTop, int index)
    {
        int row = index / ClassicDealGridHitTest.Cols;
        int col = index % ClassicDealGridHitTest.Cols;
        return new(
            ownerLeft + ClassicDealGridHitTest.Left + (col * ClassicDealGridHitTest.ColWidth),
            ownerTop + ClassicDealGridHitTest.Top + (row * ClassicDealGridHitTest.RowHeight),
            ClassicDealGridHitTest.ColWidth,
            ClassicDealGridHitTest.RowHeight);
    }

    public static LegacyDealWindowTextAnchor GetItemTooltipAnchor(int ownerLeft, int ownerTop, int index)
    {
        int row = index / ClassicDealGridHitTest.Cols;
        int col = index % ClassicDealGridHitTest.Cols;
        return new(
            ownerLeft + ClassicDealGridHitTest.Left + (col * ClassicDealGridHitTest.ColWidth),
            ownerTop + ClassicDealGridHitTest.Top + ((row + 1) * ClassicDealGridHitTest.TooltipRowStride));
    }

    public static LegacyDealWindowImageDraw[] BuildImageDrawSequence(
        int remotePanelHeight,
        bool endPressed,
        bool closePressed) =>
    [
        new(LegacyDealWindowImagePart.RemoteBackground, RemotePanelImageIndex, 0, 0, true),
        new(LegacyDealWindowImagePart.LocalBackground, LocalPanelImageIndex, 0, remotePanelHeight - PanelOverlapTop, true),
        new(LegacyDealWindowImagePart.RemoteGoldButton, GoldButtonImageIndex, GoldButtonLeft, GoldButtonTop, true),
        new(LegacyDealWindowImagePart.LocalGoldButton, GoldButtonImageIndex, GoldButtonLeft, (remotePanelHeight - PanelOverlapTop) + GoldButtonTop, true),
        new(LegacyDealWindowImagePart.LocalEndButton, EndButtonImageIndex, EndButtonLeft, (remotePanelHeight - PanelOverlapTop) + EndButtonTop, endPressed),
        new(LegacyDealWindowImagePart.LocalCloseButton, CloseButtonImageIndex, CloseButtonLeft, (remotePanelHeight - PanelOverlapTop) + CloseButtonTop, closePressed)
    ];
}
