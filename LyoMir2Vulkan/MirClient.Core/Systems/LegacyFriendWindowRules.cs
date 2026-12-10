using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyFriendWindowPage
{
    Friends = 0,
    Master = 1,
    BlackList = 2
}

public enum LegacyFriendWindowButton
{
    None = 0,
    Close = 1,
    ScrollUp = 2,
    ScrollDown = 3,
    FriendsTab = 4,
    MasterTab = 5,
    BlackListTab = 6,
    Add = 7,
    Delete = 8
}

public readonly record struct LegacyFriendWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyFriendWindowLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyFriendWindowButtonControlSpec(
    LegacyFriendWindowButton Button,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound);

public readonly record struct LegacyFriendWindowListControlSpec(
    int Left,
    int Top,
    int Width,
    int Height,
    int RowCount,
    int RowHeight,
    int RowBaseTop);

public static class LegacyFriendWindowRules
{
    public const int BottomButtonImageIndex = 34;
    public const int BottomButtonLeft = 209 + (30 * 4);
    public const int BottomButtonTop = 104;
    public const int BottomButtonSize = 30;

    public const int WindowImageIndex = 475;
    public const int DefaultLeft = 160;
    public const int DefaultTop = 120;
    public const int DefaultWidth = 214;
    public const int DefaultHeight = 260;

    public const int CloseImageIndex = 64;
    public const int CloseLeft = 194;
    public const int CloseTop = 2;

    public const int ScrollDownImageIndex = 396;
    public const int ScrollDownLeft = 166;
    public const int ScrollDownTop = 142;
    public const int ScrollUpImageIndex = 398;
    public const int ScrollUpLeft = 166;
    public const int ScrollUpTop = 90;

    public const int FriendsTabImageIndex = 481;
    public const int FriendsTabLeft = 17;
    public const int FriendsTabTop = 20;
    public const int MasterTabImageIndex = 482;
    public const int MasterTabLeft = 63;
    public const int MasterTabTop = 20;
    public const int BlackListTabImageIndex = 483;
    public const int BlackListTabLeft = 109;
    public const int BlackListTabTop = 20;

    public const int DeleteImageIndex = 484;
    public const int DeleteLeft = 0x61;
    public const int DeleteTop = 0xE7;
    public const int AddImageIndex = 485;
    public const int AddLeft = 0x1F;
    public const int AddTop = 0xE7;

    public const int MemoImageIndex = 478;
    public const int MemoLeft = 0x09;
    public const int MemoTop = 0x26;

    public const int ListTextLeft = 40;
    public const int ListTop = 50;
    public const int ListLineHeight = 13;
    public const int VisibleLineCount = 13;
    public const int ListHitLeft = 42;
    public const int ListHitRightInclusive = 140;
    public const int ScrollStep = VisibleLineCount - 1;

    public const int NormalTextColor = LegacyTextRenderingRules.ClWhite;
    public const int SelectedTextColor = LegacyTextRenderingRules.ClRed;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.Plain;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;

    public static LegacyFriendWindowRect GetBottomButtonRect(int bottomTop, int width = BottomButtonSize, int height = BottomButtonSize) =>
        new(BottomButtonLeft, bottomTop + BottomButtonTop, width, height);

    public static LegacyFriendWindowRect GetDefaultWindowRect() =>
        new(DefaultLeft, DefaultTop, DefaultWidth, DefaultHeight);

    public static LegacyFriendWindowRect GetButtonRect(
        LegacyFriendWindowButton button,
        int windowLeft,
        int windowTop,
        int width,
        int height)
    {
        (int x, int y) = button switch
        {
            LegacyFriendWindowButton.Close => (CloseLeft, CloseTop),
            LegacyFriendWindowButton.ScrollUp => (ScrollUpLeft, ScrollUpTop),
            LegacyFriendWindowButton.ScrollDown => (ScrollDownLeft, ScrollDownTop),
            LegacyFriendWindowButton.FriendsTab => (FriendsTabLeft, FriendsTabTop),
            LegacyFriendWindowButton.MasterTab => (MasterTabLeft, MasterTabTop),
            LegacyFriendWindowButton.BlackListTab => (BlackListTabLeft, BlackListTabTop),
            LegacyFriendWindowButton.Add => (AddLeft, AddTop),
            LegacyFriendWindowButton.Delete => (DeleteLeft, DeleteTop),
            _ => (0, 0)
        };

        return new(windowLeft + x, windowTop + y, Math.Max(0, width), Math.Max(0, height));
    }

    public static int GetActiveTabImageIndex(LegacyFriendWindowPage page) =>
        page switch
        {
            LegacyFriendWindowPage.Master => MasterTabImageIndex,
            LegacyFriendWindowPage.BlackList => BlackListTabImageIndex,
            _ => FriendsTabImageIndex
        };

    public static int GetButtonImageIndex(LegacyFriendWindowButton button) =>
        button switch
        {
            LegacyFriendWindowButton.Close => CloseImageIndex,
            LegacyFriendWindowButton.ScrollUp => ScrollUpImageIndex,
            LegacyFriendWindowButton.ScrollDown => ScrollDownImageIndex,
            LegacyFriendWindowButton.FriendsTab => FriendsTabImageIndex,
            LegacyFriendWindowButton.MasterTab => MasterTabImageIndex,
            LegacyFriendWindowButton.BlackListTab => BlackListTabImageIndex,
            LegacyFriendWindowButton.Add => AddImageIndex,
            LegacyFriendWindowButton.Delete => DeleteImageIndex,
            _ => -1
        };

    public static LegacyFriendWindowButtonControlSpec BuildButtonControlSpec(LegacyFriendWindowButton button)
    {
        int imageIndex = GetButtonImageIndex(button);
        return new LegacyFriendWindowButtonControlSpec(
            button,
            imageIndex,
            imageIndex,
            imageIndex,
            ButtonClickInvMs,
            button == LegacyFriendWindowButton.None ? MirLegacyClickSound.None : ButtonClickSound);
    }

    public static LegacyFriendWindowButton GetTabButton(LegacyFriendWindowPage page) =>
        page switch
        {
            LegacyFriendWindowPage.Master => LegacyFriendWindowButton.MasterTab,
            LegacyFriendWindowPage.BlackList => LegacyFriendWindowButton.BlackListTab,
            _ => LegacyFriendWindowButton.FriendsTab
        };

    public static LegacyFriendWindowPage GetPageForTab(LegacyFriendWindowButton button) =>
        button switch
        {
            LegacyFriendWindowButton.MasterTab => LegacyFriendWindowPage.Master,
            LegacyFriendWindowButton.BlackListTab => LegacyFriendWindowPage.BlackList,
            _ => LegacyFriendWindowPage.Friends
        };

    public static bool PageUsesNameList(LegacyFriendWindowPage page) =>
        page is LegacyFriendWindowPage.Friends or LegacyFriendWindowPage.BlackList;

    public static LegacyFriendWindowListControlSpec BuildListControlSpec(int windowHeight)
    {
        int height = Math.Max(0, windowHeight - ListTop);
        int rowCount = height <= 0 ? 0 : (height + ListLineHeight - 1) / ListLineHeight;
        return new LegacyFriendWindowListControlSpec(
            ListHitLeft,
            ListTop,
            ListHitRightInclusive - ListHitLeft + 1,
            height,
            rowCount,
            ListLineHeight,
            RowBaseTop: 0);
    }

    public static int ApplyScrollUp(int top) =>
        Math.Max(0, Math.Max(0, top) - ScrollStep);

    public static int ApplyScrollDown(int top, int lineCount)
    {
        int safeTop = Math.Max(0, top);
        if (safeTop + VisibleLineCount < Math.Max(0, lineCount))
            safeTop += ScrollStep;

        return ClampTop(safeTop, lineCount);
    }

    public static int ClampTop(int top, int lineCount)
    {
        if (lineCount <= 0)
            return 0;

        return Math.Clamp(top, 0, lineCount - 1);
    }

    public static int ClampSelectedIndex(int selectedIndex, int lineCount)
    {
        if (lineCount <= 0)
            return -1;

        if (selectedIndex < 0)
            return -1;

        return Math.Min(selectedIndex, lineCount - 1);
    }

    public static bool TryGetClickedSourceIndex(
        int mouseX,
        int mouseY,
        int windowLeft,
        int windowTop,
        int top,
        int lineCount,
        out int sourceIndex)
    {
        sourceIndex = -1;

        int localX = mouseX - windowLeft;
        int localY = mouseY - windowTop;
        if (localX < ListHitLeft ||
            localX > ListHitRightInclusive ||
            localY < ListTop)
        {
            return false;
        }

        int index = ClampTop(top, lineCount) + ((localY - ListTop) / ListLineHeight);
        if ((uint)index >= (uint)lineCount)
            return false;

        sourceIndex = index;
        return true;
    }

    public static string BuildWhisperInputText(string? name)
    {
        string safeName = name?.Trim() ?? string.Empty;
        return "/" + safeName + " ";
    }

    public static string GetAddPrompt(LegacyFriendWindowPage page) =>
        page == LegacyFriendWindowPage.BlackList ? "添加新的黑名单:" : "添加新的好友:";

    public static string BuildDeleteConfirmText(string? name) =>
        $"是否确认删除 {name?.Trim() ?? string.Empty} ？";

    public static IReadOnlyList<LegacyFriendWindowLine> BuildVisibleLines(
        IReadOnlyList<string> names,
        int top,
        int selectedIndex,
        int windowLeft,
        int windowTop)
    {
        if (names.Count == 0)
            return Array.Empty<LegacyFriendWindowLine>();

        int safeTop = ClampTop(top, names.Count);
        var result = new List<LegacyFriendWindowLine>(Math.Min(VisibleLineCount, names.Count - safeTop));
        for (int row = 0; row < VisibleLineCount; row++)
        {
            int sourceIndex = safeTop + row;
            if (sourceIndex >= names.Count)
                break;

            result.Add(new LegacyFriendWindowLine(
                sourceIndex,
                names[sourceIndex],
                windowLeft + ListTextLeft,
                windowTop + ListTop + (row * ListLineHeight),
                sourceIndex == selectedIndex ? SelectedTextColor : NormalTextColor,
                TextDrawMode));
        }

        return result;
    }

    public static bool Contains(LegacyFriendWindowRect rect, int x, int y) =>
        x >= rect.Left &&
        x < rect.RightExclusive &&
        y >= rect.Top &&
        y < rect.BottomExclusive;
}
