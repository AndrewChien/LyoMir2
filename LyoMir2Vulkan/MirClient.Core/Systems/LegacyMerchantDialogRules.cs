using System.Globalization;
using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMerchantDialogTextSegment(
    string Text,
    int X,
    int Y,
    int Width,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode,
    bool Underline,
    string Command);

public readonly record struct LegacyMerchantDialogUnderlineDraw(
    int X,
    int Y,
    int Width,
    int Height,
    int ForegroundTColor);

public readonly record struct LegacyMerchantDialogCommandHitArea(
    string Command,
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyMerchantDialogTextLayout(
    LegacyMerchantDialogTextSegment[] Segments,
    LegacyMerchantDialogUnderlineDraw[] Underlines,
    LegacyMerchantDialogCommandHitArea[] CommandHitAreas,
    int TotalLines,
    int VisibleLines,
    int TopLine,
    int MaxTop);

public enum LegacyMerchantDialogImagePart
{
    Background = 0,
    CloseButton = 1,
    ScrollUp = 2,
    ScrollDown = 3
}

public enum LegacyMerchantDialogButton
{
    None = 0,
    ScrollUp = 1,
    ScrollDown = 2
}

public readonly record struct LegacyMerchantDialogRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyMerchantDialogImageDraw(
    LegacyMerchantDialogImagePart Part,
    int ImageIndex,
    int X,
    int Y);

public static class LegacyMerchantDialogRules
{
    public const int StandardWindowImageIndex = 384;
    public const int LargeWindowImageIndex = 402;
    public const int CloseButtonImageIndex = 64;
    public const int ScrollUpImageIndex = 398;
    public const int ScrollDownImageIndex = 396;
    public const int WindowLeft = 0;
    public const int WindowTop = 0;
    public const int CloseButtonLeft = 399;
    public const int CloseButtonTop = 1;
    public const int ScrollButtonLeft = CloseButtonLeft - 16;
    public const int ScrollButtonWidth = 12;
    public const int ScrollButtonHeight = 12;
    public const int ScrollUpTop = CloseButtonTop;
    public const int ScrollDownTop = CloseButtonTop + 14;
    public const long CloseButtonClickInvMs = 150;
    public const long CommandButtonClickThrottleMs = 0;
    public const int TextLeft = 30;
    public const int TextTop = 20;
    public const int LineHeight = 16;
    public const int CommandHitHeight = 14;
    public const int CommandUnderlineOffsetY = CommandHitHeight - 1;
    public const int CommandUnderlineHeight = 1;
    public const long CommandClickCooldownMs = 500;
    public const int TextTColor = LegacyTextRenderingRules.ClWhite;
    public const int TextBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const int CommandTextTColor = 0x00FFFF;
    public const int SelectedCommandTextTColor = LegacyTextRenderingRules.ClRed;
    public const int ColorLtGrayTColor = 0xC0C0C0;
    public const int ColorDkGrayTColor = 0x808080;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.BoldOutline;
    public const LegacyTextDrawMode CommandTextDrawMode = LegacyTextDrawMode.BoldOutline;

    private const int ColorMaroonTColor = 0x000080;
    private const int ColorGreenTColor = 0x008000;
    private const int ColorOliveTColor = 0x008080;
    private const int ColorNavyTColor = 0x800000;
    private const int ColorPurpleTColor = 0x800080;
    private const int ColorTealTColor = 0x808000;
    private const int ColorGrayTColor = 0x808080;
    private const int ColorSilverTColor = 0xC0C0C0;
    private const int ColorLimeTColor = 0x00FF00;
    private const int ColorBlueTColor = 0xFF0000;
    private const int ColorFuchsiaTColor = 0xFF00FF;
    private const int ColorAquaTColor = 0xFFFF00;
    private const int ColorMoneyGreenTColor = 0xC0DCC0;
    private const int ColorSkyBlueTColor = 0xF0CAA6;
    private const int ColorCreamTColor = 0xF0FBFF;
    private const int ColorMedGrayTColor = 0xA4A0A0;

    private static readonly Dictionary<string, int> NamedTColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["clBlack"] = LegacyTextRenderingRules.ClBlack,
        ["clMaroon"] = ColorMaroonTColor,
        ["clGreen"] = ColorGreenTColor,
        ["clOlive"] = ColorOliveTColor,
        ["clNavy"] = ColorNavyTColor,
        ["clPurple"] = ColorPurpleTColor,
        ["clTeal"] = ColorTealTColor,
        ["clGray"] = ColorGrayTColor,
        ["clDkGray"] = ColorDkGrayTColor,
        ["clSilver"] = ColorSilverTColor,
        ["clLtGray"] = ColorLtGrayTColor,
        ["clRed"] = LegacyTextRenderingRules.ClRed,
        ["clLime"] = ColorLimeTColor,
        ["clYellow"] = CommandTextTColor,
        ["clBlue"] = ColorBlueTColor,
        ["clFuchsia"] = ColorFuchsiaTColor,
        ["clAqua"] = ColorAquaTColor,
        ["clWhite"] = LegacyTextRenderingRules.ClWhite,
        ["clMoneyGreen"] = ColorMoneyGreenTColor,
        ["clSkyBlue"] = ColorSkyBlueTColor,
        ["clCream"] = ColorCreamTColor,
        ["clMedGray"] = ColorMedGrayTColor,

        ["BLACK"] = LegacyTextRenderingRules.ClBlack,
        ["BROWN"] = ColorMaroonTColor,
        ["MARGENTA"] = ColorFuchsiaTColor,
        ["GREEN"] = ColorGreenTColor,
        ["LTGREEN"] = ColorOliveTColor,
        ["BLUE"] = ColorNavyTColor,
        ["LTBLUE"] = ColorBlueTColor,
        ["PURPLE"] = ColorPurpleTColor,
        ["CYAN"] = ColorTealTColor,
        ["LTCYAN"] = ColorAquaTColor,
        ["GRAY"] = ColorGrayTColor,
        ["LTGRAY"] = ColorSilverTColor,
        ["YELLOW"] = CommandTextTColor,
        ["LIME"] = ColorLimeTColor,
        ["WHITE"] = LegacyTextRenderingRules.ClWhite,
        ["RED"] = LegacyTextRenderingRules.ClRed,

        ["clScrollBar"] = 0xC8C8C8,
        ["clBackground"] = 0x000000,
        ["clActiveCaption"] = 0xD77800,
        ["clInactiveCaption"] = 0xBFDBBF,
        ["clMenu"] = LegacyTextRenderingRules.ClWhite,
        ["clWindow"] = LegacyTextRenderingRules.ClWhite,
        ["clWindowFrame"] = LegacyTextRenderingRules.ClBlack,
        ["clMenuText"] = LegacyTextRenderingRules.ClBlack,
        ["clWindowText"] = LegacyTextRenderingRules.ClBlack,
        ["clCaptionText"] = LegacyTextRenderingRules.ClWhite,
        ["clActiveBorder"] = 0xB4B4B4,
        ["clInactiveBorder"] = 0xF4F7F7,
        ["clAppWorkSpace"] = 0xABABAB,
        ["clHighlight"] = 0xD77800,
        ["clHighlightText"] = LegacyTextRenderingRules.ClWhite,
        ["clBtnFace"] = 0xF0F0F0,
        ["clBtnShadow"] = 0xA0A0A0,
        ["clGrayText"] = 0x6D6D6D,
        ["clBtnText"] = LegacyTextRenderingRules.ClBlack,
        ["clInactiveCaptionText"] = LegacyTextRenderingRules.ClBlack,
        ["clBtnHighlight"] = LegacyTextRenderingRules.ClWhite,
        ["cl3DDkShadow"] = 0x696969,
        ["cl3DLight"] = 0xE3E3E3,
        ["clInfoText"] = LegacyTextRenderingRules.ClBlack,
        ["clInfoBk"] = 0xE1FFFF,
        ["clHotLight"] = 0xCC6600,
        ["clGradientActiveCaption"] = 0xEAD1B9,
        ["clGradientInactiveCaption"] = 0xF2E4D7,
        ["clMenuHighlight"] = 0xD77800,
        ["clMenuBar"] = 0xF0F0F0
    };

    public static int SelectWindowImageIndex(string? message)
    {
        int slashCount = 0;
        if (!string.IsNullOrEmpty(message))
        {
            for (int i = 0; i < message.Length; i++)
            {
                if (message[i] == '\\')
                    slashCount++;
            }
        }

        return slashCount < 15 ? StandardWindowImageIndex : LargeWindowImageIndex;
    }

    public static int GetMaxTop(int totalLines, int visibleLines) =>
        Math.Max(0, Math.Max(0, totalLines) - Math.Max(1, visibleLines));

    public static bool HasScrollButtons(int totalLines, int visibleLines) =>
        GetMaxTop(totalLines, visibleLines) > 0;

    public static int ClampTopLine(int requestedTopLine, int totalLines, int visibleLines) =>
        Math.Clamp(requestedTopLine, 0, GetMaxTop(totalLines, visibleLines));

    public static int ApplyScrollUp(int topLine, int totalLines, int visibleLines) =>
        Math.Max(0, ClampTopLine(topLine, totalLines, visibleLines) - 1);

    public static int ApplyScrollDown(int topLine, int totalLines, int visibleLines)
    {
        int maxTop = GetMaxTop(totalLines, visibleLines);
        return Math.Min(maxTop, ClampTopLine(topLine, totalLines, visibleLines) + 1);
    }

    public static int ApplyPageUp(int topLine, int totalLines, int visibleLines)
    {
        int step = Math.Max(1, visibleLines - 1);
        return Math.Max(0, ClampTopLine(topLine, totalLines, visibleLines) - step);
    }

    public static int ApplyPageDown(int topLine, int totalLines, int visibleLines)
    {
        int maxTop = GetMaxTop(totalLines, visibleLines);
        int step = Math.Max(1, visibleLines - 1);
        return Math.Min(maxTop, ClampTopLine(topLine, totalLines, visibleLines) + step);
    }

    public static int ApplyMouseWheel(int topLine, int totalLines, int visibleLines, int wheelDelta, bool pageScroll = false)
    {
        if (wheelDelta == 0)
            return ClampTopLine(topLine, totalLines, visibleLines);

        return wheelDelta > 0
            ? (pageScroll ? ApplyPageUp(topLine, totalLines, visibleLines) : ApplyScrollUp(topLine, totalLines, visibleLines))
            : (pageScroll ? ApplyPageDown(topLine, totalLines, visibleLines) : ApplyScrollDown(topLine, totalLines, visibleLines));
    }

    public static LegacyMerchantDialogRect GetButtonRect(
        LegacyMerchantDialogButton button,
        int windowLeft,
        int windowTop,
        int width,
        int height)
    {
        (int x, int y) = button switch
        {
            LegacyMerchantDialogButton.ScrollUp => (ScrollButtonLeft, ScrollUpTop),
            LegacyMerchantDialogButton.ScrollDown => (ScrollButtonLeft, ScrollDownTop),
            _ => (0, 0)
        };

        return new(windowLeft + x, windowTop + y, Math.Max(0, width), Math.Max(0, height));
    }

    public static int GetCloseButtonDrawImageIndex(bool downed)
    {
        _ = downed;
        return CloseButtonImageIndex;
    }

    public static LegacyMerchantDialogImageDraw[] BuildImageDrawSequence(
        string? message,
        bool closeDowned,
        bool showScrollButtons = false)
    {
        if (!showScrollButtons)
        {
            return
            [
                new(LegacyMerchantDialogImagePart.Background, SelectWindowImageIndex(message), 0, 0),
                new(LegacyMerchantDialogImagePart.CloseButton, GetCloseButtonDrawImageIndex(closeDowned), CloseButtonLeft, CloseButtonTop)
            ];
        }

        return
        [
            new(LegacyMerchantDialogImagePart.Background, SelectWindowImageIndex(message), 0, 0),
            new(LegacyMerchantDialogImagePart.CloseButton, GetCloseButtonDrawImageIndex(closeDowned), CloseButtonLeft, CloseButtonTop),
            new(LegacyMerchantDialogImagePart.ScrollUp, ScrollUpImageIndex, ScrollButtonLeft, ScrollUpTop),
            new(LegacyMerchantDialogImagePart.ScrollDown, ScrollDownImageIndex, ScrollButtonLeft, ScrollDownTop)
        ];
    }

    public static bool IsCommandPressed(string? command, string? selectedMenuStr) =>
        !string.IsNullOrEmpty(command) &&
        string.Equals(command, selectedMenuStr, StringComparison.Ordinal);

    public static bool IsCommandHit(int x, int y, int left, int top, int width, int height)
    {
        if (width < 0 || height < 0)
            return false;

        return x >= left &&
            x <= left + width &&
            y >= top &&
            y <= top + height;
    }

    public static bool IsCommandClickAllowed(long nowMs, long blockedUntilMs) =>
        nowMs >= blockedUntilMs;

    public static long GetCommandBlockedUntil(long nowMs) =>
        nowMs + CommandClickCooldownMs;

    public static bool IsWindowRealArea(IMirLegacyHitMask? hitMask, int localX, int localY) =>
        hitMask == null || hitMask.IsOpaque(localX, localY);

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

    public static LegacyMerchantDialogTextLayout BuildTextLayout(
        string? message,
        int panelX,
        int panelY,
        int panelHeight,
        int requestedTopLine,
        string? selectedMenuStr,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        string[] lines = SplitClassicLines(message);
        int maxVisibleLines = Math.Max(1, (panelHeight - TextTop - 8) / Math.Max(1, LineHeight));
        int visibleLines = Math.Min(lines.Length, maxVisibleLines);
        int maxTop = GetMaxTop(lines.Length, visibleLines);
        int topLine = ClampTopLine(requestedTopLine, lines.Length, visibleLines);
        var segments = new List<LegacyMerchantDialogTextSegment>(visibleLines * 3);

        for (int i = 0; i < visibleLines; i++)
        {
            int lineIndex = topLine + i;
            if ((uint)lineIndex >= (uint)lines.Length)
                break;

            BuildLineSegments(
                lines[lineIndex],
                panelX + TextLeft,
                panelY + TextTop + (i * LineHeight),
                selectedMenuStr,
                measureTextWidth,
                segments);
        }

        LegacyMerchantDialogTextSegment[] segmentArray = segments.ToArray();
        return new LegacyMerchantDialogTextLayout(
            segmentArray,
            BuildUnderlineDraws(segmentArray),
            BuildCommandHitAreas(segmentArray),
            lines.Length,
            visibleLines,
            topLine,
            maxTop);
    }

    public static LegacyMerchantDialogCommandHitArea[] BuildCommandHitAreas(
        IReadOnlyList<LegacyMerchantDialogTextSegment> segments)
    {
        if (segments.Count == 0)
            return [];

        var hitAreas = new List<LegacyMerchantDialogCommandHitArea>(segments.Count);
        foreach (LegacyMerchantDialogTextSegment segment in segments)
        {
            if (BuildCommandHitArea(segment) is { } hitArea)
                hitAreas.Add(hitArea);
        }

        return hitAreas.ToArray();
    }

    public static LegacyMerchantDialogCommandHitArea? BuildCommandHitArea(
        LegacyMerchantDialogTextSegment segment)
    {
        if (string.IsNullOrEmpty(segment.Command) || segment.Width <= 0)
            return null;

        return new LegacyMerchantDialogCommandHitArea(
            segment.Command,
            segment.X,
            segment.Y,
            segment.Width,
            CommandHitHeight);
    }

    public static LegacyMerchantDialogUnderlineDraw[] BuildUnderlineDraws(
        IReadOnlyList<LegacyMerchantDialogTextSegment> segments)
    {
        if (segments.Count == 0)
            return [];

        var draws = new List<LegacyMerchantDialogUnderlineDraw>(segments.Count);
        foreach (LegacyMerchantDialogTextSegment segment in segments)
        {
            if (BuildUnderlineDraw(segment) is { } draw)
                draws.Add(draw);
        }

        return draws.ToArray();
    }

    public static LegacyMerchantDialogUnderlineDraw? BuildUnderlineDraw(
        LegacyMerchantDialogTextSegment segment)
    {
        if (!segment.Underline || segment.Width <= 0)
            return null;

        return new LegacyMerchantDialogUnderlineDraw(
            segment.X,
            segment.Y + CommandUnderlineOffsetY,
            segment.Width,
            CommandUnderlineHeight,
            segment.ForegroundTColor);
    }

    public static string[] SplitClassicLines(string? message)
    {
        if (string.IsNullOrEmpty(message))
            return [];

        var lines = new List<string>();
        string source = message;
        int start = 0;
        while (start < source.Length)
        {
            int split = source.IndexOf('\\', start);
            if (split < 0)
            {
                if (start < source.Length)
                    lines.Add(source[start..]);
                break;
            }

            if (split > start)
                lines.Add(source[start..split]);

            start = split + 1;
        }

        return lines.ToArray();
    }

    private static void BuildLineSegments(
        string line,
        int baseX,
        int baseY,
        string? selectedMenuStr,
        Func<string, int> measureTextWidth,
        List<LegacyMerchantDialogTextSegment> segments)
    {
        int sx = 0;
        string data = line ?? string.Empty;

        while (data.Length > 0)
        {
            int lt = data.IndexOf('<');
            int gt = lt >= 0 ? data.IndexOf('>', lt + 1) : -1;
            if (lt < 0 || gt < 0)
            {
                AddText(data, TextTColor, underline: false, command: string.Empty);
                break;
            }

            string prefix = lt > 0 ? CollapseClassicPrefixSpaces(data[..lt]) : string.Empty;
            string tag = data.Substring(lt + 1, gt - lt - 1);
            data = gt + 1 < data.Length ? data[(gt + 1)..] : string.Empty;

            if (!string.IsNullOrEmpty(prefix))
                AddText(prefix, TextTColor, underline: false, command: string.Empty);

            if (TryParseColorTag(tag, out int color, out string colorText))
            {
                if (!string.IsNullOrEmpty(colorText))
                    AddText(colorText, color, underline: false, command: string.Empty);
                continue;
            }

            if (TryParseCommandTag(tag, out string label, out string command))
            {
                int commandColor = IsCommandPressed(command, selectedMenuStr)
                    ? SelectedCommandTextTColor
                    : CommandTextTColor;
                AddText(label, commandColor, underline: true, command);
            }
        }

        void AddText(string text, int foregroundTColor, bool underline, string command)
        {
            if (string.IsNullOrEmpty(text))
                return;

            int width = Math.Max(0, measureTextWidth(text));
            segments.Add(new LegacyMerchantDialogTextSegment(
                text,
                baseX + sx,
                baseY,
                width,
                foregroundTColor,
                TextBackgroundTColor,
                underline ? CommandTextDrawMode : TextDrawMode,
                underline,
                command));
            sx += width;
        }
    }

    private static string CollapseClassicPrefixSpaces(string text)
    {
        int firstSpace = text.IndexOf(' ');
        if (firstSpace <= 0)
            return text;

        string result = text;
        while (result.Contains("  ", StringComparison.Ordinal))
            result = result.Replace("  ", " ", StringComparison.Ordinal);
        return result;
    }

    private static bool TryParseColorTag(string tag, out int color, out string text)
    {
        color = TextTColor;
        text = string.Empty;

        string source = tag.TrimStart(' ', '\t', ',');
        if (!source.StartsWith("COLOR=", StringComparison.OrdinalIgnoreCase))
            return false;

        SplitColorSpecAndText(source, out string colorSpec, out text);
        color = ParseDelphiTColor(colorSpec);
        return true;
    }

    private static void SplitColorSpecAndText(string source, out string colorSpec, out string text)
    {
        colorSpec = string.Empty;
        text = string.Empty;

        string payload = source.Length > 6 ? source[6..] : string.Empty;
        if (payload.Length == 0)
            return;

        int split = IndexOfColorSeparator(payload, 0);
        if (split < 0)
        {
            colorSpec = payload;
            return;
        }

        colorSpec = payload[..split];
        text = split + 1 < payload.Length ? payload[(split + 1)..] : string.Empty;

        if (colorSpec.Length == 0 ||
            TryParseDelphiTColor(colorSpec, out _) ||
            payload[split] == ',')
        {
            return;
        }

        if (TryFindSpacedColorSpec(payload, split + 1, out int specEnd, out int textSplit))
        {
            colorSpec = payload[..specEnd];
            text = textSplit + 1 < payload.Length ? payload[(textSplit + 1)..] : string.Empty;
        }
    }

    private static bool TryFindSpacedColorSpec(string payload, int start, out int specEnd, out int textSplit)
    {
        specEnd = 0;
        textSplit = payload.Length;
        int index = start;

        while (index < payload.Length)
        {
            while (index < payload.Length && IsColorWhitespace(payload[index]))
                index++;

            if (index >= payload.Length || payload[index] == ',')
                return false;

            int nextSplit = IndexOfColorSeparator(payload, index);
            int candidateEnd = nextSplit < 0 ? payload.Length : nextSplit;
            string candidate = payload[..candidateEnd];
            if (TryParseDelphiTColor(candidate, out _))
            {
                specEnd = candidateEnd;
                textSplit = nextSplit < 0 ? payload.Length : nextSplit;
                return true;
            }

            if (nextSplit < 0 || payload[nextSplit] == ',')
                return false;

            index = nextSplit + 1;
        }

        return false;
    }

    private static int IndexOfColorSeparator(string text, int start)
    {
        for (int i = Math.Max(0, start); i < text.Length; i++)
        {
            if (IsColorSeparator(text[i]))
                return i;
        }

        return -1;
    }

    private static bool IsColorSeparator(char c) => IsColorWhitespace(c) || c == ',';

    private static bool IsColorWhitespace(char c) => c is ' ' or '\t';

    private static bool TryParseCommandTag(string tag, out string label, out string command)
    {
        label = string.Empty;
        command = string.Empty;

        if (string.IsNullOrEmpty(tag))
            return false;

        int slash = tag.IndexOf('/');
        if (slash < 0)
        {
            label = tag;
            return label.Length > 0;
        }

        label = tag[..slash];
        command = slash + 1 < tag.Length ? tag[(slash + 1)..] : string.Empty;
        return label.Length > 0;
    }

    private static int ParseDelphiTColor(string spec)
    {
        return TryParseDelphiTColor(spec, out int color)
            ? color
            : TextTColor;
    }

    private static bool TryParseDelphiTColor(string spec, out int color)
    {
        if (string.IsNullOrWhiteSpace(spec))
        {
            color = TextTColor;
            return false;
        }

        string value = spec.Trim();
        if (value[0] == '#')
        {
            if (int.TryParse(value.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                color = parsed;
                return true;
            }

            color = TextTColor;
            return false;
        }

        if (value[0] == '$')
        {
            if (int.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int parsed))
            {
                color = parsed;
                return true;
            }

            color = TextTColor;
            return false;
        }

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numeric))
        {
            color = numeric;
            return true;
        }

        string compact = RemoveColorNameWhitespace(value);
        if (NamedTColors.TryGetValue(compact, out int named))
        {
            color = named;
            return true;
        }

        color = TextTColor;
        return false;
    }

    private static string RemoveColorNameWhitespace(string value)
    {
        int count = 0;
        char[] buffer = new char[value.Length];
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (IsColorWhitespace(c))
                continue;

            buffer[count++] = c;
        }

        return count == value.Length
            ? value
            : new string(buffer, 0, count);
    }
}
