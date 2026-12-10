namespace MirClient.Core.Systems;

public enum LegacySystemMessageArea
{
    Top,
    BottomLeft,
    BottomRight,
    Center
}

public readonly record struct LegacySystemMessageVisualLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacySystemMessageArea Area);

public readonly record struct LegacyCenterSystemMessage(
    string Text,
    int ForegroundTColor,
    int BackgroundTColor,
    int Seconds,
    long TimestampMs);

public static class LegacySystemMessageVisualRules
{
    public const int MaxStackedLines = 10;
    public const int MaxCenterLines = 5;
    public const long TopTtlMs = 3_000;
    public const long BottomLeftTtlMs = 3_000;
    public const long BottomRightTtlMs = 4_000;

    public const int FontSizeDip = LegacyTextRenderingRules.DefaultFontSizeDip;
    public const int ShadowOffsetX = LegacyTextRenderingRules.ShadowOffsetX;
    public const int ShadowOffsetY = LegacyTextRenderingRules.ShadowOffsetY;
    public const int LineHeight = 16;

    public const int TopX = 20;
    public const int TopY = 30;
    public const int TopYWhenHeroStatusVisible = 88;
    public const int BottomLeftX = 20;
    public const int BottomLeftYFromBottom = 250;
    public const int BottomRightYFromBottom = 270;
    public const int BottomRightPadding = 14;
    public const int CenterYFromBottom = 220;
    public const int CenterXBias = 14;
    public const int CenterFormatMaxRewrites = 10;
    public const ushort CenterColorParamRemapFrom = 65023;
    public const ushort CenterColorParamRemapTo = 64024;

    public const int MarqueeBarHeight = 28;
    public const int MarqueeTop = 6;
    public const int MarqueeRightPadding = 5;
    public const int MarqueeSpacingAfterPreviousWidth = 82;
    public const float MarqueeScrollPixelsPerFrame = 1f;
    public const int MarqueeFontSizeDip = 11;
    public const bool MarqueeBold = true;

    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClWhite = LegacyTextRenderingRules.ClWhite;
    public const int ClRed = LegacyTextRenderingRules.ClRed;
    public const int ClGreen = LegacyTextRenderingRules.ClGreen;
    public const int ClLime = LegacyTextRenderingRules.ClLime;

    public static IReadOnlyList<LegacySystemMessageVisualLine> BuildTopLines(
        IReadOnlyList<string> messages,
        bool heroStatusVisible)
    {
        int y = heroStatusVisible ? TopYWhenHeroStatusVisible : TopY;
        return BuildVerticalLines(messages, TopX, y, LineHeight, ClGreen, LegacySystemMessageArea.Top);
    }

    public static IReadOnlyList<LegacySystemMessageVisualLine> BuildBottomLeftLines(
        IReadOnlyList<string> messages,
        int screenHeight)
    {
        int y = Math.Max(0, screenHeight - BottomLeftYFromBottom);
        var lines = new List<LegacySystemMessageVisualLine>(Math.Min(messages.Count, MaxStackedLines));

        for (int i = 0; i < messages.Count && i < MaxStackedLines; i++)
        {
            string text = messages[i];
            lines.Add(new LegacySystemMessageVisualLine(
                text,
                BottomLeftX,
                y - (i * LineHeight),
                ResolveBottomLeftForegroundTColor(text),
                ClBlack,
                LegacySystemMessageArea.BottomLeft));
        }

        return lines;
    }

    public static IReadOnlyList<LegacySystemMessageVisualLine> BuildBottomRightLines(
        IReadOnlyList<string> messages,
        int screenWidth,
        int screenHeight,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        int y = Math.Max(0, screenHeight - BottomRightYFromBottom);
        var lines = new List<LegacySystemMessageVisualLine>(Math.Min(messages.Count, MaxStackedLines));

        for (int i = 0; i < messages.Count && i < MaxStackedLines; i++)
        {
            string text = messages[i];
            int width = Math.Max(0, measureTextWidth(text));
            int x = screenWidth - width - BottomRightPadding;
            lines.Add(new LegacySystemMessageVisualLine(
                text,
                x,
                y - (i * LineHeight),
                ClRed,
                ClBlack,
                LegacySystemMessageArea.BottomRight));
        }

        return lines;
    }

    public static IReadOnlyList<LegacySystemMessageVisualLine> BuildCenterLines(
        IReadOnlyList<LegacyCenterSystemMessage> messages,
        int screenWidth,
        int screenHeight,
        long nowMs,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        int y = screenHeight - CenterYFromBottom;
        var lines = new List<LegacySystemMessageVisualLine>(Math.Min(messages.Count, MaxCenterLines));

        for (int i = messages.Count - 1; i >= 0; i--)
        {
            if (lines.Count >= MaxCenterLines)
                break;

            LegacyCenterSystemMessage message = messages[i];
            int elapsedSeconds = GetElapsedSeconds(nowMs, message.TimestampMs);
            if (elapsedSeconds >= message.Seconds)
                continue;

            string text = FormatCenterMessageForDraw(message.Text, message.Seconds - elapsedSeconds);
            int width = Math.Max(0, measureTextWidth(text));
            int x = ((screenWidth - width) / 2) + CenterXBias;
            lines.Add(new LegacySystemMessageVisualLine(
                text,
                x,
                y,
                message.ForegroundTColor,
                message.BackgroundTColor,
                LegacySystemMessageArea.Center));
            y -= LineHeight;
        }

        return lines;
    }

    public static int ResolveBottomLeftForegroundTColor(string? text) =>
        ContainsLegacyAuraText(text) ? ClLime : ClRed;

    public static bool ContainsLegacyAuraText(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        return text.Contains("灵气", StringComparison.Ordinal) ||
               text.Contains("ÁéÆø", StringComparison.Ordinal);
    }

    public static bool ShouldDrawMarquee(
        int index,
        int count,
        float nextOffset,
        float nextTextWidth)
    {
        if (index == count - 1)
            return true;

        if (index < 0 || index >= count - 1)
            return false;

        return nextOffset >= Math.Max(0f, nextTextWidth) + MarqueeSpacingAfterPreviousWidth;
    }

    public static float GetMarqueeX(int screenWidth, float offset) =>
        Math.Max(0, screenWidth) - MarqueeRightPadding - Math.Max(0f, offset);

    public static bool ShouldRemoveMarquee(float offset, float textWidth, int screenWidth) =>
        offset >= Math.Max(0f, textWidth) + Math.Max(0, screenWidth);

    public static string NormalizeCenterMessageText(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var normalized = text.ToCharArray();
        int start = 0;
        int rewrites = 0;

        while (start < normalized.Length && rewrites < CenterFormatMaxRewrites)
        {
            int percentIndex = Array.IndexOf(normalized, '%', start);
            if (percentIndex < 0)
                break;

            if (percentIndex + 1 < normalized.Length)
            {
                if (normalized[percentIndex + 1] == 't')
                {
                    normalized[percentIndex + 1] = 'd';
                }
                else
                {
                    normalized[percentIndex] = ' ';
                    normalized[percentIndex + 1] = ' ';
                }
            }
            else
            {
                normalized[percentIndex] = ' ';
            }

            start = percentIndex + 1;
            rewrites++;
        }

        return new string(normalized);
    }

    public static string FormatCenterMessageForDraw(string text, int remainingSeconds)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains("%d", StringComparison.Ordinal))
            return text;

        return text.Replace(
            "%d",
            Math.Max(0, remainingSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
    }

    public static int NormalizeCenterSeconds(int seconds) => Math.Max(1, seconds);

    public static ushort NormalizeCenterColorParam(ushort colorParam) =>
        colorParam == CenterColorParamRemapFrom ? CenterColorParamRemapTo : colorParam;

    public static int ArgbToLegacyTColor(uint argb)
    {
        int r = (int)((argb >> 16) & 0xFF);
        int g = (int)((argb >> 8) & 0xFF);
        int b = (int)(argb & 0xFF);
        return r | (g << 8) | (b << 16);
    }

    private static IReadOnlyList<LegacySystemMessageVisualLine> BuildVerticalLines(
        IReadOnlyList<string> messages,
        int x,
        int y,
        int lineHeight,
        int foreground,
        LegacySystemMessageArea area)
    {
        var lines = new List<LegacySystemMessageVisualLine>(Math.Min(messages.Count, MaxStackedLines));

        for (int i = 0; i < messages.Count && i < MaxStackedLines; i++)
        {
            lines.Add(new LegacySystemMessageVisualLine(
                messages[i],
                x,
                y + (i * lineHeight),
                foreground,
                ClBlack,
                area));
        }

        return lines;
    }

    private static int GetElapsedSeconds(long nowMs, long timestampMs)
    {
        long elapsedMs = Math.Max(0, nowMs - timestampMs);
        return (int)(elapsedMs / 1000);
    }
}
