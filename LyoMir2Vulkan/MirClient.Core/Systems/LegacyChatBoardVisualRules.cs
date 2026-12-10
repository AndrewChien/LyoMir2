using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public readonly record struct LegacyChatBoardVisualLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int BackgroundWidth,
    int BackgroundHeight);

public readonly record struct LegacyChatBoardTextLine(
    string Text,
    int ForegroundTColor,
    int BackgroundTColor,
    byte? ForegroundPaletteIndex = null,
    byte? BackgroundPaletteIndex = null);

public readonly record struct LegacyChatBoardTextDrawLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int BackgroundWidth,
    int BackgroundHeight,
    int ForegroundTColor,
    int BackgroundTColor,
    int FontSizeDip,
    bool FontBold,
    LegacyTextDrawMode DrawMode,
    byte? ForegroundPaletteIndex = null,
    byte? BackgroundPaletteIndex = null);

public readonly record struct LegacyChatBoardClickRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightInclusive => Left + Width;
    public int BottomInclusive => Top + Height;
}

public enum LegacyChatWindowButtonKind
{
    None = 0,
    Status = 1,
    Range = 2
}

public enum LegacyChatScrollHitKind
{
    None = 0,
    PrevButton = 1,
    NextButton = 2,
    Thumb = 3
}

public static class LegacyChatBoardVisualRules
{
    public const int MaxLines = 200;
    public const int ViewChatLine = 9;
    public const int Left = 208;
    public const int TopFromBottom = 130;
    public const int LineHeight = 12;
    public const int BoxWidthCenterOffset = 214;
    public const int ClickWidth = 374;
    public const int DefaultChatWindowLines = 12;
    public const int MinChatWindowLines = 4;
    public const int MaxChatWindowLines = 12;
    public const int ChatWindowLineStep = 4;
    public const int BottomGap = TopFromBottom - (ViewChatLine * LineHeight);
    public const int ClickHeight = LineHeight * ViewChatLine;
    public const int ExpandedWindowHitLeft = 21;
    public const int ExpandedWindowHitWidth = 316;
    public const int ExpandedWindowLocalTopBase = -204;
    public const int ExpandedWindowLineOffsetBase = 12;
    public const int ExpandedWindowLineOffsetStep = 15;
    public const int ExpandedWindowDirectPaintLineCount = ViewChatLine;
    public const bool ExpandedWindowDirectPaintHasActiveBackgroundDraw = false;
    public const bool ExpandedWindowDirectPaintHasActiveTextDraw = false;
    public const int ScrollButtonLeftFromRight = 207;
    public const int ScrollPrevTopFromBottom = 135;
    public const int ScrollNextTopFromBottom = 28;
    public const int ScrollTrackTopFromBottom = 127;
    public const int ScrollThumbTopFromBottom = 126;
    public const int ScrollSlotLength = 101;
    public const int ScrollMaxPosition = 300;
    public const int ScrollTrackImageIndex = 20;
    public const int ScrollPrevImageIndex = 21;
    public const int ScrollPrevDownImageIndex = 23;
    public const int ScrollNextImageIndex = 24;
    public const int ScrollNextDownImageIndex = 26;
    public const int ScrollThumbImageIndex = 27;
    public const int ChatStatusButtonOffsetX = 133;
    public const int ChatStatusButtonOffsetY = 2;
    public const int ChatRangeButtonOffsetX = 158;
    public const int ChatRangeButtonOffsetY = 3;
    public const int ChatWindowButtonWidth = 18;
    public const int ChatWindowButtonHeight = 17;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound ChatWindowButtonClickSound = MirLegacyClickSound.Normal;
    public const MirLegacyClickSound ChatScrollButtonClickSound = MirLegacyClickSound.None;
    public const string FontName = LegacyTextRenderingRules.DefaultFontName;
    public const int FontSize = LegacyTextRenderingRules.DefaultFontSize;
    public const int FontSizeDip = LegacyTextRenderingRules.DefaultFontSizeDip;
    public const bool FontBold = false;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.Plain;

    public static int GetBoxWidth(int screenWidth)
    {
        int width = ((Math.Max(0, screenWidth) / 2) - BoxWidthCenterOffset) * 2;
        return Math.Max(0, width);
    }

    public static int GetTop(int screenHeight) => GetTop(screenHeight, ViewChatLine);

    public static LegacyChatBoardClickRect GetClickRect(int screenHeight) =>
        GetClickRect(screenHeight, ViewChatLine);

    public static bool ContainsClickPoint(int mouseX, int mouseY, int screenHeight)
        => ContainsClickPoint(mouseX, mouseY, screenHeight, ViewChatLine);

    public static LegacyChatBoardClickRect GetClickRect(int screenHeight, int visibleLineCount)
    {
        int lines = NormalizeVisibleLineCount(visibleLineCount);
        return new(Left, GetTop(screenHeight, lines), ClickWidth, lines * LineHeight);
    }

    public static int GetTop(int screenHeight, int visibleLineCount)
    {
        int bottom = Math.Max(0, Math.Max(0, screenHeight) - BottomGap);
        return Math.Max(0, bottom - (NormalizeVisibleLineCount(visibleLineCount) * LineHeight));
    }

    public static int GetVisibleLineCount(bool chatPanelVisible, int chatWindowLines) =>
        chatPanelVisible ? NormalizeChatWindowLines(chatWindowLines) : ViewChatLine;

    public static int GetNextChatWindowLines(int current)
    {
        int next = current + ChatWindowLineStep;
        if (next > MaxChatWindowLines || next % ChatWindowLineStep != 0)
            next = MinChatWindowLines;

        return next;
    }

    public static int GetMoveButtonSlotLength(int chatWindowLines)
    {
        int lines = NormalizeChatWindowLines(chatWindowLines);
        return LineHeight * ((int)Math.Round(lines * 1.25d, MidpointRounding.AwayFromZero) + 3);
    }

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static MirLegacyClickSound GetChatWindowButtonClickSound(LegacyChatWindowButtonKind button) =>
        button == LegacyChatWindowButtonKind.None ? MirLegacyClickSound.None : ChatWindowButtonClickSound;

    public static bool TryGetChatStatusImageOffset(bool downed, bool arrived, out int imageOffset)
    {
        if (downed)
        {
            imageOffset = 0;
            return true;
        }

        if (arrived)
        {
            imageOffset = 1;
            return true;
        }

        imageOffset = 0;
        return false;
    }

    public static int GetChatRangeImageOffset(bool downed, bool arrived) =>
        !downed && arrived ? 1 : 0;

    public static bool TryGetChatScrollHitImage(LegacyChatScrollHitKind kind, out int imageIndex)
    {
        imageIndex = kind switch
        {
            LegacyChatScrollHitKind.PrevButton => ScrollPrevImageIndex,
            LegacyChatScrollHitKind.NextButton => ScrollNextImageIndex,
            LegacyChatScrollHitKind.Thumb => ScrollThumbImageIndex,
            _ => -1
        };

        return imageIndex >= 0;
    }

    public static int GetExpandedWindowVerticalOffset(int chatWindowLines) =>
        (ExpandedWindowLineOffsetBase - NormalizeChatWindowLines(chatWindowLines)) * ExpandedWindowLineOffsetStep;

    public static int GetExpandedWindowLocalHitTop(int chatWindowLines) =>
        ExpandedWindowLocalTopBase + GetExpandedWindowVerticalOffset(chatWindowLines);

    public static int GetExpandedWindowLocalHitBottom() =>
        ExpandedWindowLocalTopBase + (ViewChatLine * LineHeight);

    public static LegacyChatBoardClickRect GetExpandedWindowLocalHitRect(int chatWindowLines)
    {
        int top = GetExpandedWindowLocalHitTop(chatWindowLines);
        int bottom = GetExpandedWindowLocalHitBottom();
        return new(
            ExpandedWindowHitLeft,
            top,
            ExpandedWindowHitWidth,
            Math.Max(0, bottom - top));
    }

    public static bool ContainsExpandedWindowLocalClickPoint(int localX, int localY, int chatWindowLines)
    {
        int top = GetExpandedWindowLocalHitTop(chatWindowLines);
        int bottom = GetExpandedWindowLocalHitBottom();
        if (top > bottom)
            return false;

        return localX >= ExpandedWindowHitLeft &&
               localX <= ExpandedWindowHitLeft + ExpandedWindowHitWidth &&
               localY >= top &&
               localY <= bottom;
    }

    public static int ToExpandedWindowLocalX(int mouseX) =>
        mouseX - Left + ExpandedWindowHitLeft;

    public static int ToExpandedWindowLocalY(int mouseY, int screenHeight, int chatWindowLines)
    {
        int screenTop = GetTop(screenHeight, GetVisibleLineCount(chatPanelVisible: true, chatWindowLines));
        return mouseY - screenTop + GetExpandedWindowLocalHitTop(chatWindowLines);
    }

    public static bool ContainsExpandedWindowScreenClickPoint(
        int mouseX,
        int mouseY,
        int screenHeight,
        int chatWindowLines) =>
        ContainsExpandedWindowLocalClickPoint(
            ToExpandedWindowLocalX(mouseX),
            ToExpandedWindowLocalY(mouseY, screenHeight, chatWindowLines),
            chatWindowLines);

    public static bool TryGetExpandedWindowLocalClickedSourceIndex(
        int localX,
        int localY,
        int chatBoardTop,
        int lineCount,
        int chatWindowLines,
        out int sourceIndex)
    {
        sourceIndex = -1;
        if (lineCount <= 0 || !ContainsExpandedWindowLocalClickPoint(localX, localY, chatWindowLines))
            return false;

        int top = Math.Clamp(chatBoardTop, 0, lineCount - 1);
        int row = (localY - GetExpandedWindowLocalHitTop(chatWindowLines)) / LineHeight;
        int index = top + row;
        if ((uint)index >= (uint)lineCount)
            return false;

        sourceIndex = index;
        return true;
    }

    public static bool TryGetExpandedWindowScreenClickedSourceIndex(
        int mouseX,
        int mouseY,
        int chatBoardTop,
        int lineCount,
        int screenHeight,
        int chatWindowLines,
        out int sourceIndex) =>
        TryGetExpandedWindowLocalClickedSourceIndex(
            ToExpandedWindowLocalX(mouseX),
            ToExpandedWindowLocalY(mouseY, screenHeight, chatWindowLines),
            chatBoardTop,
            lineCount,
            chatWindowLines,
            out sourceIndex);

    public static int GetScrollButtonLeft(int screenWidth) =>
        Math.Max(0, screenWidth) - ScrollButtonLeftFromRight;

    public static int GetScrollTrackTop(int screenHeight) =>
        Math.Max(0, screenHeight) - ScrollTrackTopFromBottom;

    public static int GetScrollPrevTop(int screenHeight) =>
        Math.Max(0, screenHeight) - ScrollPrevTopFromBottom;

    public static int GetScrollNextTop(int screenHeight) =>
        Math.Max(0, screenHeight) - ScrollNextTopFromBottom;

    public static int GetScrollThumbBaseTop(int screenHeight) =>
        Math.Max(0, screenHeight) - ScrollThumbTopFromBottom;

    public static int ApplyScrollPrevButton(int chatBoardTop, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        return Math.Max(0, Math.Clamp(chatBoardTop, 0, lineCount - 1) - 1);
    }

    public static int ApplyScrollNextButton(int chatBoardTop, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int maxTop = lineCount - 1;
        return Math.Min(maxTop, Math.Clamp(chatBoardTop, 0, maxTop) + 1);
    }

    public static int ResolveScrollPosition(int chatBoardTop, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int top = Math.Clamp(chatBoardTop, 0, lineCount - 1);
        return Math.Clamp(RoundLegacy(ScrollMaxPosition / (double)(lineCount - 1) * top), 0, ScrollMaxPosition);
    }

    public static int ResolveScrollThumbOffset(int chatBoardTop, int lineCount, int thumbHeight)
    {
        int travel = ScrollSlotLength - Math.Max(0, thumbHeight);
        if (travel <= 0)
            return 0;

        int position = ResolveScrollPosition(chatBoardTop, lineCount);
        return Math.Clamp(RoundLegacy(travel / (double)ScrollMaxPosition * position), 0, travel);
    }

    public static int ResolveScrollThumbTop(int screenHeight, int thumbHeight, int chatBoardTop, int lineCount) =>
        GetScrollThumbBaseTop(screenHeight) + ResolveScrollThumbOffset(chatBoardTop, lineCount, thumbHeight);

    public static int ResolveScrollPositionFromThumbTop(int thumbTop, int screenHeight, int thumbHeight)
    {
        int travel = ScrollSlotLength - Math.Max(0, thumbHeight);
        if (travel <= 0)
            return 0;

        int at = Math.Clamp(thumbTop, GetScrollThumbBaseTop(screenHeight), GetScrollThumbBaseTop(screenHeight) + travel);
        return Math.Clamp(RoundLegacy((at - GetScrollThumbBaseTop(screenHeight)) / (travel / (double)ScrollMaxPosition)), 0, ScrollMaxPosition);
    }

    public static int ResolveScrollChatBoardTopFromPosition(int position, int lineCount)
    {
        if (lineCount <= 1)
            return 0;

        int safePosition = Math.Clamp(position, 0, ScrollMaxPosition);
        return Math.Clamp(RoundLegacy((lineCount - 1) / (double)ScrollMaxPosition * safePosition), 0, lineCount - 1);
    }

    public static int ResolveScrollChatBoardTopFromThumbTop(int thumbTop, int screenHeight, int thumbHeight, int lineCount) =>
        ResolveScrollChatBoardTopFromPosition(
            ResolveScrollPositionFromThumbTop(thumbTop, screenHeight, thumbHeight),
            lineCount);

    public static int ResolveScrollChatBoardTopFromDrag(
        int startThumbTop,
        int startPointerY,
        int currentPointerY,
        int screenHeight,
        int thumbHeight,
        int lineCount) =>
        ResolveScrollChatBoardTopFromThumbTop(
            startThumbTop + (currentPointerY - startPointerY),
            screenHeight,
            thumbHeight,
            lineCount);

    public static bool ContainsClickPoint(int mouseX, int mouseY, int screenHeight, int visibleLineCount)
    {
        LegacyChatBoardClickRect rect = GetClickRect(screenHeight, visibleLineCount);
        return mouseX >= rect.Left &&
               mouseX <= rect.RightInclusive &&
               mouseY >= rect.Top &&
               mouseY <= rect.BottomInclusive;
    }

    public static bool TryGetClickedSourceIndex(
        int mouseX,
        int mouseY,
        int chatBoardTop,
        int lineCount,
        int screenHeight,
        out int sourceIndex)
        => TryGetClickedSourceIndex(mouseX, mouseY, chatBoardTop, lineCount, screenHeight, ViewChatLine, out sourceIndex);

    public static bool TryGetClickedSourceIndex(
        int mouseX,
        int mouseY,
        int chatBoardTop,
        int lineCount,
        int screenHeight,
        int visibleLineCount,
        out int sourceIndex)
    {
        sourceIndex = -1;
        if (lineCount <= 0 || !ContainsClickPoint(mouseX, mouseY, screenHeight, visibleLineCount))
            return false;

        int top = Math.Clamp(chatBoardTop, 0, lineCount - 1);
        int row = (mouseY - GetTop(screenHeight, visibleLineCount)) / LineHeight;
        int index = top + row;
        if ((uint)index >= (uint)lineCount)
            return false;

        sourceIndex = index;
        return true;
    }

    public static string BuildClickInputText(string? clickedLine, bool ctrl)
    {
        string line = clickedLine ?? string.Empty;
        if (ctrl)
            return line;

        return "/" + ExtractReplyUserName(line) + " ";
    }

    public static string ExtractReplyUserName(string? line)
    {
        if (string.IsNullOrEmpty(line))
            return string.Empty;

        _ = LegacyTextTokenRules.GetValidStr3(line, ['(', '!', '*', '/', ')'], out string firstToken);
        _ = LegacyTextTokenRules.GetValidStr3(firstToken, [' ', '=', ':'], out string userName);

        if (userName.Length == 0)
            return string.Empty;

        return userName[0] is '/' or '(' or ' ' or '[' ? string.Empty : userName;
    }

    public static int MeasureFontManagerTextWidth(string? text)
    {
        string safeText = text ?? string.Empty;
        int legacyAnsiLength = MirLegacyAnsiText.ByteCount(safeText);
        return LegacyTextRenderingRules.MeasureTextWidthA(
            safeText,
            bold: FontBold,
            fontSize: FontSize,
            fallbackMeasureTextWidth: static value =>
                MirLegacyAnsiText.ByteCount(value) * LegacyTextRenderingRules.TextWidthAPlainCharWidth,
            legacyAnsiLength);
    }

    public static IReadOnlyList<string> WrapLine(string text, int maxWidth) =>
        WrapLine(text, maxWidth, MeasureFontManagerTextWidth);

    public static IReadOnlyList<string> WrapLine(
        string text,
        int maxWidth,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        if (string.IsNullOrEmpty(text))
            return Array.Empty<string>();

        if (maxWidth <= 0)
            return new[] { text };

        var result = new List<string>();
        string remaining = text;
        while (remaining.Length > 0)
        {
            string temp = string.Empty;
            bool wrapped = false;

            for (int i = 0; i < remaining.Length;)
            {
                int take = GetNextTextElementLength(remaining, i);
                temp += remaining.Substring(i, take);
                i += take;

                if (measureTextWidth(temp) > maxWidth)
                {
                    result.Add(temp);
                    string rest = i < remaining.Length ? remaining.Substring(i) : string.Empty;
                    remaining = rest.Length > 0 ? " " + rest : string.Empty;
                    wrapped = true;
                    break;
                }
            }

            if (!wrapped)
            {
                if (temp.Length > 0)
                    result.Add(temp);
                break;
            }
        }

        return result;
    }

    public static IReadOnlyList<LegacyChatBoardVisualLine> BuildVisibleLines(
        IReadOnlyList<string> lines,
        int chatBoardTop,
        int screenHeight,
        Func<string, int> measureTextWidth)
        => BuildVisibleLines(lines, chatBoardTop, screenHeight, ViewChatLine, measureTextWidth);

    public static IReadOnlyList<LegacyChatBoardVisualLine> BuildVisibleLines(
        IReadOnlyList<string> lines,
        int chatBoardTop,
        int screenHeight)
        => BuildVisibleLines(lines, chatBoardTop, screenHeight, ViewChatLine, MeasureFontManagerTextWidth);

    public static IReadOnlyList<LegacyChatBoardVisualLine> BuildVisibleLines(
        IReadOnlyList<string> lines,
        int chatBoardTop,
        int screenHeight,
        int visibleLineCount)
        => BuildVisibleLines(lines, chatBoardTop, screenHeight, visibleLineCount, MeasureFontManagerTextWidth);

    public static IReadOnlyList<LegacyChatBoardVisualLine> BuildVisibleLines(
        IReadOnlyList<string> lines,
        int chatBoardTop,
        int screenHeight,
        int visibleLineCount,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        if (lines.Count == 0)
            return Array.Empty<LegacyChatBoardVisualLine>();

        int visibleLines = NormalizeVisibleLineCount(visibleLineCount);
        int top = Math.Clamp(chatBoardTop, 0, lines.Count - 1);
        int y = GetTop(screenHeight, visibleLines);
        var result = new List<LegacyChatBoardVisualLine>(Math.Min(visibleLines, lines.Count - top));

        for (int i = 0; i < visibleLines; i++)
        {
            int sourceIndex = top + i;
            if (sourceIndex >= lines.Count)
                break;

            string text = lines[sourceIndex];
            result.Add(new LegacyChatBoardVisualLine(
                sourceIndex,
                text,
                Left,
                y + (i * LineHeight),
                Math.Max(0, measureTextWidth(text)),
                LineHeight));
        }

        return result;
    }

    public static IReadOnlyList<LegacyChatBoardTextDrawLine> BuildTextDrawLines(
        IReadOnlyList<LegacyChatBoardTextLine> lines,
        int chatBoardTop,
        int screenHeight,
        int visibleLineCount)
    {
        if (lines.Count == 0)
            return Array.Empty<LegacyChatBoardTextDrawLine>();

        string[] texts = new string[lines.Count];
        for (int i = 0; i < lines.Count; i++)
            texts[i] = lines[i].Text;

        IReadOnlyList<LegacyChatBoardVisualLine> visualLines =
            BuildVisibleLines(texts, chatBoardTop, screenHeight, visibleLineCount, MeasureFontManagerTextWidth);
        var result = new List<LegacyChatBoardTextDrawLine>(visualLines.Count);
        for (int i = 0; i < visualLines.Count; i++)
        {
            LegacyChatBoardVisualLine visual = visualLines[i];
            if ((uint)visual.SourceIndex >= (uint)lines.Count)
                break;

            LegacyChatBoardTextLine source = lines[visual.SourceIndex];
            result.Add(new LegacyChatBoardTextDrawLine(
                visual.SourceIndex,
                visual.Text,
                visual.X,
                visual.Y,
                visual.BackgroundWidth,
                visual.BackgroundHeight,
                source.ForegroundTColor,
                source.BackgroundTColor,
                FontSizeDip,
                FontBold,
                TextDrawMode,
                source.ForegroundPaletteIndex,
                source.BackgroundPaletteIndex));
        }

        return result;
    }

    private static int NormalizeChatWindowLines(int chatWindowLines) =>
        chatWindowLines is MinChatWindowLines or 8 or MaxChatWindowLines
            ? chatWindowLines
            : DefaultChatWindowLines;

    private static int NormalizeVisibleLineCount(int visibleLineCount) =>
        Math.Max(1, visibleLineCount);

    private static int RoundLegacy(double value) =>
        (int)Math.Round(value, MidpointRounding.ToEven);

    private static int GetNextTextElementLength(string text, int index)
    {
        if (index + 1 < text.Length &&
            char.IsHighSurrogate(text[index]) &&
            char.IsLowSurrogate(text[index + 1]))
        {
            return 2;
        }

        return 1;
    }

}
