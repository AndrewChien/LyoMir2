using System.Text;

namespace MirClient.Core.Systems;

public readonly record struct LegacySpeechTextLine(
    string Text,
    int LineIndex,
    int Width,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacySpeechTextRules
{
    public const int SayDurationMs = 4_000;
    public const int MaxLineWidth = 200;
    public const int MaxLines = 5;
    public const int LineHeight = 14;
    public const int NormalLineSpacingFactor = 16;
    public const int StallLineSpacingFactor = 14;
    public const int StallHpLineSpacingFactor = 16;
    public const int StallOffsetY = -35;
    public const int ForegroundRgb = LegacyTextRenderingRules.ClWhite;
    public const int DeadForegroundRgb = 0x808080;
    public const int OutlineRgb = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode DrawMode = LegacyTextDrawMode.BoldOutline;
    public const bool UsesBackgroundSurface = false;
    public const bool UsesBorder = false;
    public const bool UsesTransparentFill = false;
    public const bool UsesNameTextLayer = true;

    public static IReadOnlyList<LegacySpeechTextLine> BuildVisualLines(
        string? text,
        int centerX,
        int sayY,
        bool isDead,
        bool isStallOpen,
        bool showHpNumber,
        int maxHp,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        IReadOnlyList<LegacySpeechWrappedLine> wrapped = BuildWrappedLines(text, measureTextWidth);
        if (wrapped.Count == 0)
            return Array.Empty<LegacySpeechTextLine>();

        var result = new List<LegacySpeechTextLine>(wrapped.Count);
        int lineCount = wrapped.Count;
        int foreground = isDead ? DeadForegroundRgb : ForegroundRgb;
        bool hpOffset = !isDead && isStallOpen && showHpNumber && maxHp > 1;

        for (int i = 0; i < wrapped.Count; i++)
        {
            LegacySpeechWrappedLine line = wrapped[i];
            int y;
            if (isStallOpen)
            {
                if (isDead)
                    y = sayY - (lineCount * StallLineSpacingFactor) + (i * LineHeight) + StallOffsetY;
                else if (hpOffset)
                    y = sayY - (lineCount * StallHpLineSpacingFactor) + (i * LineHeight) + StallOffsetY;
                else
                    y = sayY - (lineCount * StallLineSpacingFactor) + (i * LineHeight);
            }
            else
            {
                y = sayY - (lineCount * NormalLineSpacingFactor) + (i * LineHeight);
            }

            result.Add(new LegacySpeechTextLine(
                line.Text,
                i,
                line.Width,
                centerX - (line.Width / 2),
                y,
                foreground,
                OutlineRgb,
                DrawMode));
        }

        return result;
    }

    public static IReadOnlyList<LegacySpeechWrappedLine> BuildWrappedLines(
        string? text,
        Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

        string remaining = string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();
        if (remaining.Length == 0)
            return Array.Empty<LegacySpeechWrappedLine>();

        var lines = new List<LegacySpeechWrappedLine>(MaxLines);
        while (remaining.Length > 0 && lines.Count < MaxLines)
        {
            var builder = new StringBuilder();
            int consumed = 0;
            int width = 0;

            foreach (Rune rune in remaining.EnumerateRunes())
            {
                string value = rune.ToString();
                builder.Append(value);
                consumed += value.Length;
                width = Math.Max(0, measureTextWidth(builder.ToString()));
                if (width > MaxLineWidth)
                    break;
            }

            if (builder.Length == 0)
                break;

            lines.Add(new LegacySpeechWrappedLine(builder.ToString(), width));
            if (consumed >= remaining.Length)
                break;

            remaining = remaining[consumed..];
        }

        return lines;
    }
}

public readonly record struct LegacySpeechWrappedLine(string Text, int Width);
