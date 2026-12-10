namespace MirClient.Core.Systems;

public readonly record struct LegacyChatRecordWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyChatRecordWindowLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacyChatRecordWindowRules
{
    public const int WindowImageIndex = 1150;
    public const int ToggleButtonImageIndex = 1151;
    public const int CloseImageIndex = 233;
    public const int CloseDownImageIndex = CloseImageIndex + 1;
    public const int ScrollTrackImageIndex = 574;
    public const int ScrollThumbImageIndex = 581;
    public const int PrevImageIndex = 292;
    public const int NextImageIndex = 294;

    public const int WindowWidth = 400;
    public const int WindowHeight = 261;
    public const int WindowTopExtraOffset = 100;
    public const int BottomPanelHeight = 251;
    public const int ToggleButtonLeft = 209 + (30 * 5);
    public const int ToggleButtonTop = 104;
    public const int ToggleButtonSize = 30;

    public const int CloseLeft = 394;
    public const int CloseTop = 0;
    public const int ScrollTrackLeft = 365;
    public const int ScrollTrackTop = 42;
    public const int ScrollTrackSourceHeight = 200;
    public const int ScrollThumbLeft = 366;
    public const int ScrollThumbTop = 42 + 15;
    public const int ScrollSlotLength = 171;
    public const int ScrollMaxPosition = 300;
    public const int PrevLeft = 366;
    public const int PrevTop = 42;
    public const int NextLeft = 366;
    public const int NextTop = 42 + 209 - 24 - 1;

    public const int ListLeft = 17;
    public const int ListTop = 45;
    public const int ListRightExclusive = 362;
    public const int ListBottomExclusive = 240;
    public const int ListMouseBottomExclusive = ListBottomExclusive + (15 * 3);
    public const int VisibleLineCount = 15;
    public const int TextLeft = 20;
    public const int TextTop = 45;
    public const int TextLineStep = 13;
    public const int HitLineStep = 15;
    public const int NormalTextColor = LegacyTextRenderingRules.ClSilver;
    public const int HoverTextColor = LegacyTextRenderingRules.ClWhite;
    public const int SelectedTextColor = LegacyTextRenderingRules.ClRed;
    public const int TextOutlineColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.BoldOutline;
    public const int ButtonClickInvMs = 150;

    public static int GetWindowLeft(int screenWidth) =>
        (Math.Max(0, screenWidth) - WindowWidth) / 2;

    public static int GetWindowTop(int screenHeight) =>
        (Math.Max(0, screenHeight) - WindowHeight - WindowTopExtraOffset) / 2;

    public static LegacyChatRecordWindowRect GetWindowRect(int screenWidth, int screenHeight) =>
        new(GetWindowLeft(screenWidth), GetWindowTop(screenHeight), WindowWidth, WindowHeight);

    public static int GetBottomTop(int screenHeight) =>
        Math.Max(0, Math.Max(0, screenHeight) - BottomPanelHeight);

    public static LegacyChatRecordWindowRect GetToggleButtonRect(int screenHeight) =>
        new(ToggleButtonLeft, GetBottomTop(screenHeight) + ToggleButtonTop, ToggleButtonSize, ToggleButtonSize);

    public static LegacyChatRecordWindowRect GetCloseRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + CloseLeft, windowTop + CloseTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyChatRecordWindowRect GetPrevRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + PrevLeft, windowTop + PrevTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyChatRecordWindowRect GetNextRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + NextLeft, windowTop + NextTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyChatRecordWindowRect GetScrollThumbRect(int windowLeft, int windowTop, int width, int height, int top, int lineCount) =>
        new(
            windowLeft + ScrollThumbLeft,
            windowTop + ResolveScrollThumbTop(height, top, lineCount),
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyChatRecordWindowRect GetListMouseRect(int windowLeft, int windowTop) =>
        new(
            windowLeft + ListLeft,
            windowTop + ListTop,
            ListRightExclusive - ListLeft,
            ListMouseBottomExclusive - ListTop);

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static int ApplyPrevButton(int top, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        return Math.Max(0, Math.Clamp(top, 0, lineCount - 1) - 1);
    }

    public static int ApplyNextButton(int top, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int maxTop = lineCount - 1;
        return Math.Min(maxTop, Math.Clamp(top, 0, maxTop) + 1);
    }

    public static int ResolveScrollPosition(int top, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int safeTop = Math.Clamp(top, 0, lineCount - 1);
        return Math.Clamp(RoundLegacy(ScrollMaxPosition / (double)(lineCount - 1) * safeTop), 0, ScrollMaxPosition);
    }

    public static int ResolveScrollThumbOffset(int top, int lineCount, int thumbHeight)
    {
        int travel = ScrollSlotLength - Math.Max(0, thumbHeight);
        if (travel <= 0)
            return 0;

        int position = ResolveScrollPosition(top, lineCount);
        return Math.Clamp(RoundLegacy(travel / (double)ScrollMaxPosition * position), 0, travel);
    }

    public static int ResolveScrollThumbTop(int thumbHeight, int top, int lineCount) =>
        ScrollThumbTop + ResolveScrollThumbOffset(top, lineCount, thumbHeight);

    public static int ResolveScrollPositionFromThumbTop(int thumbTop, int windowTop, int thumbHeight)
    {
        int travel = ScrollSlotLength - Math.Max(0, thumbHeight);
        if (travel <= 0)
            return 0;

        int baseTop = windowTop + ScrollThumbTop;
        int at = Math.Clamp(thumbTop, baseTop, baseTop + travel);
        return Math.Clamp(RoundLegacy((at - baseTop) / (travel / (double)ScrollMaxPosition)), 0, ScrollMaxPosition);
    }

    public static int ResolveTopFromPosition(int position, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int safePosition = Math.Clamp(position, 0, ScrollMaxPosition);
        return Math.Clamp(RoundLegacy((lineCount - 1) / (double)ScrollMaxPosition * safePosition), 0, lineCount - 1);
    }

    public static int ResolveTopFromThumbTop(int thumbTop, int windowTop, int thumbHeight, int lineCount) =>
        ResolveTopFromPosition(ResolveScrollPositionFromThumbTop(thumbTop, windowTop, thumbHeight), lineCount);

    public static int ResolveTopFromDrag(
        int startThumbTop,
        int startPointerY,
        int currentPointerY,
        int windowTop,
        int thumbHeight,
        int lineCount) =>
        ResolveTopFromThumbTop(startThumbTop + (currentPointerY - startPointerY), windowTop, thumbHeight, lineCount);

    public static bool TryGetMouseRow(
        int mouseX,
        int mouseY,
        int windowLeft,
        int windowTop,
        out int row)
    {
        row = -1;
        int localX = mouseX - windowLeft;
        int localY = mouseY - windowTop;
        if (localX < ListLeft ||
            localX >= ListRightExclusive ||
            localY < ListTop ||
            localY >= ListMouseBottomExclusive)
        {
            return false;
        }

        row = (localY - ListTop) / HitLineStep;
        return true;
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
        if (!TryGetMouseRow(mouseX, mouseY, windowLeft, windowTop, out int row))
            return false;

        int index = Math.Clamp(top, 0, Math.Max(0, lineCount - 1)) + row;
        if ((uint)index >= (uint)lineCount)
            return false;

        sourceIndex = index;
        return true;
    }

    public static bool TryBuildClickInputText(string? recordLine, bool ctrl, out string inputText)
    {
        inputText = string.Empty;
        string remaining = LegacyTextTokenRules.GetValidStr3(recordLine, [' '], out _);
        _ = LegacyTextTokenRules.GetValidStr3(remaining, [' '], out string chatToken);
        if (chatToken.Length == 0)
            return false;

        inputText = ctrl ? chatToken : "/" + LegacyChatBoardVisualRules.ExtractReplyUserName(chatToken) + " ";
        return true;
    }

    public static IReadOnlyList<LegacyChatRecordWindowLine> BuildVisibleLines(
        IReadOnlyList<string> records,
        int top,
        int windowLeft,
        int windowTop,
        int selectedIndex,
        int mouseRow,
        int rightClip = 0)
    {
        if (records.Count == 0)
            return Array.Empty<LegacyChatRecordWindowLine>();

        int safeTop = Math.Clamp(top, 0, records.Count - 1);
        int safeRightClip = Math.Max(0, rightClip);
        var result = new List<LegacyChatRecordWindowLine>(Math.Min(VisibleLineCount, records.Count - safeTop));
        for (int row = 0; row < VisibleLineCount; row++)
        {
            int sourceIndex = safeTop + row;
            if (sourceIndex >= records.Count)
                break;

            int color = sourceIndex == selectedIndex
                ? SelectedTextColor
                : row == mouseRow ? HoverTextColor : NormalTextColor;

            result.Add(new LegacyChatRecordWindowLine(
                sourceIndex,
                records[sourceIndex],
                windowLeft + TextLeft - safeRightClip,
                windowTop + TextTop + (row * TextLineStep),
                color,
                TextOutlineColor,
                TextDrawMode));
        }

        return result;
    }

    public static bool Contains(LegacyChatRecordWindowRect rect, int x, int y) =>
        x >= rect.Left &&
        x < rect.RightExclusive &&
        y >= rect.Top &&
        y < rect.BottomExclusive;

    private static int RoundLegacy(double value) =>
        (int)Math.Round(value, MidpointRounding.ToEven);
}
