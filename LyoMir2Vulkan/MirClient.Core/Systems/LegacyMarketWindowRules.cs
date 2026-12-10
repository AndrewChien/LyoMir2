using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyMarketWindowButton
{
    None = 0,
    Prev = 1,
    Next = 2,
    Refresh = 3,
    Find = 4,
    Buy = 5,
    SellCancel = 6,
    Cancel = 7,
    Memo = 8,
    Close = 9
}

public enum LegacyMarketButtonResourceLibrary
{
    None = 0,
    WMain = 1,
    WMain3 = 2
}

public enum LegacyMarketKeyAction
{
    None = 0,
    Close = 1,
    Find = 2,
    PrevPage = 3,
    NextPage = 4,
    SelectPrevious = 5,
    SelectNext = 6
}

public readonly record struct LegacyMarketRect(int Left, int Top, int Width, int Height);

public readonly record struct LegacyMarketButtonLayout(
    LegacyMarketWindowButton Button,
    int Left,
    int Top,
    int ImageIndex,
    LegacyMarketButtonResourceLibrary ResourceLibrary,
    bool VisibleInBuyMode,
    bool VisibleInSelfMode);

public readonly record struct LegacyMarketTextLine(string Text, int X, int Y, int TColor);

public readonly record struct LegacyMarketRowSource(
    string ItemName,
    int SellPrice,
    int SellState,
    string? Seller,
    int UpgCount);

public static class LegacyMarketWindowRules
{
    public const int WindowLeft = 0;
    public const int WindowTop = 176;
    public const int WindowImageIndex = 176;

    public const int FindEditLeft = 15;
    public const int FindEditTop = 331;
    public const int FindEditWidth = 132;
    public const int FindEditHeight = 16;
    public const int FindMaxGbkBytes = 14;

    public const int PrevButtonLeft = 216;
    public const int PrevButtonTop = 355;
    public const int PrevButtonImageIndex = 388;
    public const int NextButtonLeft = 303;
    public const int NextButtonTop = 355;
    public const int NextButtonImageIndex = 387;
    public const int RefreshButtonLeft = 259;
    public const int RefreshButtonTop = 356;
    public const int RefreshButtonImageIndex = 177;

    public const int BuyButtonLeft = 330;
    public const int BuyButtonTop = 326;
    public const int BuyButtonImageIndex = 178;
    public const int SellCancelButtonLeft = 330;
    public const int SellCancelButtonTop = 326;
    public const int SellCancelButtonImageIndex = 197;
    public const int CancelButtonLeft = 397;
    public const int CancelButtonTop = 326;
    public const int CancelButtonImageIndex = 180;
    public const int FindButtonLeft = 145;
    public const int FindButtonTop = 326;
    public const int FindButtonImageIndex = 182;
    public const int MemoButtonLeft = 300;
    public const int MemoButtonTop = 326;
    public const int MemoButtonImageIndex = 187;
    public const int CloseButtonLeft = 446;
    public const int CloseButtonTop = 6;
    public const int CloseButtonImageIndex = 64;

    public const int LineHeight = 19;
    public const int VisibleRows = 10;
    public const int RowHitLeft = 6;
    public const int RowHitRightInclusive = 448;
    public const int RowHitTop = 64;
    public const int RowHitBottomInclusive = 254;
    public const int RowTextTop = 69;
    public const int RowSelectMarkLeft = 43;
    public const int RowSelectMarkTop = 67;
    public const int ItemNameTextLeft = 40;
    public const int PriceTextLeft = 170;
    public const int SellerTextLeft = 365;
    public const int SoldSellerTextLeft = 350;

    public const int TitleTextLeft = 184;
    public const int TitleTextTop = 16;
    public const int PageTextLeft = 374;
    public const int PageMaxTextLeft = 404;
    public const int HeaderItemTextLeft = 60;
    public const int HeaderPriceTextLeft = 225;
    public const int HeaderWhoTextLeft = 377;
    public const int HeaderTextTop = 46;

    public const int SellDateTextLeft = 34;
    public const int SellDateTextTop = 276;
    public const int ExpireDateTextTop = 292;
    public const int DetailIconLeft = 229;
    public const int DetailIconTop = 268;
    public const int DetailIconWidth = 36;
    public const int DetailIconHeight = 32;
    public const int TooltipLeft = 270;
    public const int TooltipTop = 268;

    public const int FocusCaptureLeft = 36;
    public const int FocusCaptureTop = 92;
    public const int FocusCaptureRightInclusive = 477;
    public const int FocusCaptureBottomInclusive = 282;

    public const int BuyMode = 1;
    public const int SelfMode = 2;
    public const int SellingState = 1;
    public const int SoldState = 2;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound RowSelectClickSound = MirLegacyClickSound.Glass;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound PageButtonClickSound = MirLegacyClickSound.Glass;

    public const int ClYellow = 0x00FFFF;
    public const int ClAqua = 0xFFFF00;
    public const int ThrottleChatForegroundTColor = ClYellow;
    public const int ThrottleChatBackgroundTColor = LegacyTextRenderingRules.ClRed;

    public const string BuyThrottledChatBoardMessage = "一定时间内不能连使用.";
    public const string RefreshThrottledChatBoardMessage = "一定时间内不能连续刷新列表.";
    public const string FindThrottledChatBoardMessage = "请稍候片刻使用...";
    public const string BuyInsufficientGoldMessage = "[提示]: 你的金币不足.";
    public const string GetPayConfirmMessage = "确认收取物品出售得到的金额吗?";

    public const bool MemoButtonHasClickHandler = false;
    public const bool ModernPanelFallbackEnabled = false;
    public const bool ModernDetailFallbackEnabled = false;

    public static bool ShouldDrawModernPanelFallback() =>
        ModernPanelFallbackEnabled;

    public static bool ShouldHitTestModernPanelFallback() =>
        ModernPanelFallbackEnabled;

    public static bool ShouldDrawModernDetailFallback() =>
        ModernDetailFallbackEnabled;

    public static bool ShouldHitTestModernDetailFallback() =>
        ModernDetailFallbackEnabled;

    public static LegacyMarketRect GetWindowRect(int imageWidth, int imageHeight) =>
        new(WindowLeft, WindowTop, Math.Max(0, imageWidth), Math.Max(0, imageHeight));

    public static LegacyMarketRect GetFindEditRect(int windowLeft, int windowTop) =>
        new(windowLeft + FindEditLeft, windowTop + FindEditTop, FindEditWidth, FindEditHeight);

    public static bool TryGetButtonLayout(LegacyMarketWindowButton button, out LegacyMarketButtonLayout layout)
    {
        layout = button switch
        {
            LegacyMarketWindowButton.Prev => new(button, PrevButtonLeft, PrevButtonTop, PrevButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain, true, true),
            LegacyMarketWindowButton.Next => new(button, NextButtonLeft, NextButtonTop, NextButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain, true, true),
            LegacyMarketWindowButton.Refresh => new(button, RefreshButtonLeft, RefreshButtonTop, RefreshButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, true, true),
            LegacyMarketWindowButton.Find => new(button, FindButtonLeft, FindButtonTop, FindButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, true, false),
            LegacyMarketWindowButton.Buy => new(button, BuyButtonLeft, BuyButtonTop, BuyButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, true, false),
            LegacyMarketWindowButton.SellCancel => new(button, SellCancelButtonLeft, SellCancelButtonTop, SellCancelButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, false, true),
            LegacyMarketWindowButton.Cancel => new(button, CancelButtonLeft, CancelButtonTop, CancelButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, true, true),
            LegacyMarketWindowButton.Memo => new(button, MemoButtonLeft, MemoButtonTop, MemoButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain3, true, false),
            LegacyMarketWindowButton.Close => new(button, CloseButtonLeft, CloseButtonTop, CloseButtonImageIndex, LegacyMarketButtonResourceLibrary.WMain, true, true),
            _ => default
        };

        return button is not LegacyMarketWindowButton.None;
    }

    public static bool IsButtonVisible(LegacyMarketWindowButton button, int userMode)
    {
        if (!TryGetButtonLayout(button, out LegacyMarketButtonLayout layout))
            return false;

        return userMode == SelfMode ? layout.VisibleInSelfMode : layout.VisibleInBuyMode;
    }

    public static LegacyMarketWindowButton GetActionButton(int userMode) =>
        userMode == SelfMode ? LegacyMarketWindowButton.SellCancel : LegacyMarketWindowButton.Buy;

    public static string GetTitleText(int userMode) =>
        userMode == SelfMode ? "我的寄售物品" : "寄售物品列表";

    public static string GetWhoHeaderText(int userMode) =>
        userMode == SelfMode ? "状态" : "卖家";

    public static string FormatSellStateText(int userMode, int sellState, string? seller)
    {
        string safeSeller = (seller ?? string.Empty).Trim();
        if (userMode == SelfMode)
        {
            return sellState switch
            {
                SellingState => "正在寄售",
                SoldState => "已经出售",
                _ => sellState.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
        }

        return sellState == SoldState ? $"{safeSeller}(已出售)" : safeSeller;
    }

    public static string FormatBuyConfirmMessage(int sellPrice, string? itemName) =>
        $"确认使用 {sellPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)} 金币购买{(itemName ?? string.Empty)}吗?";

    public static string FormatCancelSellConfirmMessage(string? itemName) =>
        $"确认取消物品 {(itemName ?? string.Empty)} 的寄售吗?";

    public static bool TryGetSelfActionConfirmMessage(int sellState, string? itemName, out string message)
    {
        message = sellState switch
        {
            SellingState => FormatCancelSellConfirmMessage(itemName),
            SoldState => GetPayConfirmMessage,
            _ => string.Empty
        };

        return message.Length > 0;
    }

    public static int GetRowTextTColor(bool selected, int sellState, int upgCount)
    {
        if (selected)
            return LegacyTextRenderingRules.ClRed;
        if (sellState == SoldState)
            return ClYellow;
        if (upgCount > 0)
            return ClAqua;

        return LegacyTextRenderingRules.ClWhite;
    }

    public static int GetLocalPageNumber(int menuTop) =>
        (Math.Max(0, menuTop) + VisibleRows) / VisibleRows;

    public static string FormatCurrentPageText(int menuTop) =>
        GetLocalPageNumber(menuTop).ToString().PadLeft(4);

    public static string FormatMaxPageText(int recvMaxPage) =>
        "/ " + Math.Max(1, recvMaxPage).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string FormatSellPriceText(int sellPrice) =>
        sellPrice.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

    public static IReadOnlyList<LegacyMarketTextLine> BuildHeaderTextLines(
        int userMode,
        int windowLeft,
        int windowTop,
        int menuTop,
        int recvMaxPage)
    {
        const int color = LegacyTextRenderingRules.ClWhite;
        return
        [
            new(GetTitleText(userMode), windowLeft + TitleTextLeft, windowTop + TitleTextTop, color),
            new(FormatCurrentPageText(menuTop), windowLeft + PageTextLeft, windowTop + TitleTextTop, color),
            new(FormatMaxPageText(recvMaxPage), windowLeft + PageMaxTextLeft, windowTop + TitleTextTop, color),
            new("物品", windowLeft + HeaderItemTextLeft, windowTop + HeaderTextTop, color),
            new("价格", windowLeft + HeaderPriceTextLeft, windowTop + HeaderTextTop, color),
            new(GetWhoHeaderText(userMode), windowLeft + HeaderWhoTextLeft, windowTop + HeaderTextTop, color)
        ];
    }

    public static IReadOnlyList<LegacyMarketTextLine> BuildVisibleRowTextLines(
        int userMode,
        int windowLeft,
        int windowTop,
        int menuTop,
        int selectedIndex,
        IReadOnlyList<LegacyMarketRowSource> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        int top = Math.Max(0, menuTop);
        int shown = Math.Min(VisibleRows, Math.Max(0, rows.Count - top));
        if (shown <= 0)
            return Array.Empty<LegacyMarketTextLine>();

        var result = new List<LegacyMarketTextLine>(shown * 4);
        for (int row = 0; row < shown; row++)
        {
            int index = top + row;
            LegacyMarketRowSource source = rows[index];
            bool selected = index == selectedIndex;
            int color = GetRowTextTColor(selected, source.SellState, source.UpgCount);
            int y = windowTop + RowTextTop + (row * LineHeight);

            if (selected)
            {
                result.Add(new LegacyMarketTextLine(
                    ((char)7).ToString(),
                    windowLeft + RowSelectMarkLeft,
                    windowTop + RowSelectMarkTop + (row * LineHeight),
                    color));
            }

            result.Add(new LegacyMarketTextLine(source.ItemName, windowLeft + ItemNameTextLeft, y, color));
            result.Add(new LegacyMarketTextLine(FormatSellPriceText(source.SellPrice), windowLeft + PriceTextLeft, y, color));

            string stateText = FormatSellStateText(userMode, source.SellState, source.Seller);
            int stateX = userMode == BuyMode && source.SellState == SoldState
                ? SoldSellerTextLeft
                : SellerTextLeft;
            result.Add(new LegacyMarketTextLine(stateText, windowLeft + stateX, y, color));
        }

        return result;
    }

    public static IReadOnlyList<LegacyMarketTextLine> BuildDetailTextLines(
        int windowLeft,
        int windowTop,
        string? rawSellDate)
    {
        if (!TryBuildDetailDateTexts(rawSellDate, out string sellDateText, out string expireDateText))
            return Array.Empty<LegacyMarketTextLine>();

        const int color = LegacyTextRenderingRules.ClWhite;
        return
        [
            new(sellDateText, windowLeft + SellDateTextLeft, windowTop + SellDateTextTop, color),
            new(expireDateText, windowLeft + SellDateTextLeft, windowTop + ExpireDateTextTop, color)
        ];
    }

    public static bool TryBuildDetailDateTexts(string? rawDate, out string sellDateText, out string expireDateText)
    {
        sellDateText = string.Empty;
        expireDateText = string.Empty;

        string raw = (rawDate ?? string.Empty).Trim();
        if (raw.Length < 10)
            return false;

        raw = raw[..10];
        for (int i = 0; i < raw.Length; i++)
        {
            if (!char.IsDigit(raw[i]))
                return false;
        }

        int year = 2000 + int.Parse(raw[..2], System.Globalization.CultureInfo.InvariantCulture);
        int month = int.Parse(raw.Substring(2, 2), System.Globalization.CultureInfo.InvariantCulture);
        int day = int.Parse(raw.Substring(4, 2), System.Globalization.CultureInfo.InvariantCulture);
        int hour = int.Parse(raw.Substring(6, 2), System.Globalization.CultureInfo.InvariantCulture);
        int minute = int.Parse(raw.Substring(8, 2), System.Globalization.CultureInfo.InvariantCulture);

        try
        {
            var soldAt = new DateTime(year, month, day, hour, minute, 0);
            sellDateText = "寄售日期: " + soldAt.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            expireDateText = "寄售到期: " + soldAt.AddDays(100).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    public static LegacyMarketRect GetDetailIconDrawRect(int windowLeft, int windowTop, int imageWidth, int imageHeight)
    {
        int drawW = Math.Min(DetailIconWidth, Math.Max(0, imageWidth));
        int drawH = Math.Min(DetailIconHeight, Math.Max(0, imageHeight));
        int x = windowLeft + DetailIconLeft + ((DetailIconWidth - drawW) / 2);
        int y = windowTop + DetailIconTop + ((DetailIconHeight - drawH) / 2);
        return new LegacyMarketRect(x, y, drawW, drawH);
    }

    public static (int X, int Y) GetTooltipAnchor(int windowLeft, int windowTop) =>
        (windowLeft + TooltipLeft, windowTop + TooltipTop);

    public static string NormalizeFindText(string? input)
    {
        string trimmed = (input ?? string.Empty).Trim();
        return MirLegacyAnsiText.CopyByBytes(trimmed, 1, FindMaxGbkBytes);
    }

    public static bool TryGetThrottledChatBoardMessage(LegacyMarketWindowButton button, out string message)
    {
        message = button switch
        {
            LegacyMarketWindowButton.Buy => BuyThrottledChatBoardMessage,
            LegacyMarketWindowButton.Refresh => RefreshThrottledChatBoardMessage,
            LegacyMarketWindowButton.Find => FindThrottledChatBoardMessage,
            _ => string.Empty
        };

        return message.Length > 0;
    }

    public static MirLegacyClickSound GetButtonClickSound(LegacyMarketWindowButton button) =>
        button switch
        {
            LegacyMarketWindowButton.Prev or LegacyMarketWindowButton.Next => PageButtonClickSound,
            LegacyMarketWindowButton.Memo or LegacyMarketWindowButton.None => MirLegacyClickSound.None,
            _ => ButtonClickSound
        };

    public static int GetButtonDrawImageIndex(LegacyMarketWindowButton button, bool downed)
    {
        if (!TryGetButtonLayout(button, out LegacyMarketButtonLayout layout))
            return -1;

        return layout.ImageIndex;
    }

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static LegacyMarketKeyAction ResolveKeyDownAction(int legacyKey) =>
        legacyKey switch
        {
            MirLegacyKeys.Escape => LegacyMarketKeyAction.Close,
            MirLegacyKeys.Enter => LegacyMarketKeyAction.Find,
            MirLegacyKeys.Up => LegacyMarketKeyAction.SelectPrevious,
            MirLegacyKeys.Down => LegacyMarketKeyAction.SelectNext,
            MirLegacyKeys.Left => LegacyMarketKeyAction.PrevPage,
            MirLegacyKeys.Right => LegacyMarketKeyAction.NextPage,
            _ => LegacyMarketKeyAction.None
        };

    public static bool TryGetKeyboardSelectionIndex(
        int selectedIndex,
        int menuTop,
        int itemCount,
        bool previous,
        out int nextIndex)
    {
        nextIndex = selectedIndex;

        if (selectedIndex < 0)
            return false;

        int safeTop = Math.Max(0, menuTop);
        int safeCount = Math.Max(0, itemCount);
        if (selectedIndex >= safeCount)
            return false;

        if (previous)
        {
            int candidate = selectedIndex - 1;
            if (safeTop > candidate)
                return false;

            nextIndex = candidate;
            return true;
        }

        int candidateNext = selectedIndex + 1;
        if (safeTop + VisibleRows <= candidateNext)
            return false;

        if (candidateNext >= safeCount)
            return false;

        nextIndex = candidateNext;
        return true;
    }

    public static bool TryGetClickedRowIndex(int localX, int localY, int menuTop, int itemCount, out int index)
    {
        index = -1;

        if (localX < RowHitLeft ||
            localX > RowHitRightInclusive ||
            localY < RowHitTop ||
            localY > RowHitBottomInclusive)
        {
            return false;
        }

        int row = (localY - RowTextTop) / LineHeight;
        if ((uint)row >= VisibleRows)
            return false;

        int candidate = Math.Max(0, menuTop) + row;
        if ((uint)candidate >= (uint)Math.Max(0, itemCount))
            return false;

        index = candidate;
        return true;
    }

    public static int ApplyPrevTop(int menuTop) =>
        Math.Max(0, menuTop - VisibleRows);

    public static bool TryApplyNextTop(int menuTop, int itemCount, int recvMaxPage, out int nextTop, out bool requestNextPage)
    {
        nextTop = Math.Max(0, menuTop);
        requestNextPage = false;

        int maxNum = Math.Max(0, recvMaxPage) * VisibleRows;
        if (maxNum < Math.Max(0, itemCount) || maxNum < nextTop + (VisibleRows * 2 - 1))
            return false;

        nextTop += VisibleRows;
        requestNextPage = Math.Max(0, itemCount) <= nextTop;
        return true;
    }

    public static bool IsFocusCaptureLocalPoint(int localX, int localY) =>
        localX >= FocusCaptureLeft &&
        localX <= FocusCaptureRightInclusive &&
        localY >= FocusCaptureTop &&
        localY <= FocusCaptureBottomInclusive;
}
