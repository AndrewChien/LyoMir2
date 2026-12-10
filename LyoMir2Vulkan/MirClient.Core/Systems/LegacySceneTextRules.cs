namespace MirClient.Core.Systems;

public readonly record struct LegacySceneNameVisualLine(
    string Text,
    int LineIndex,
    bool DrawText,
    bool UseExploreColor);

public readonly record struct LegacySceneActorNameParts(
    string UserName,
    string DescUserName);

public static class LegacySceneTextRules
{
    public const int NameLineHeight = 12;
    public const int MaxNameLines = 11;
    public const int OutlineRgb = LegacyTextRenderingRules.ClBlack;
    public const int ExploreNameRgb = LegacyTextRenderingRules.ClLime;
    public const LegacyTextDrawMode NameDrawMode = LegacyTextDrawMode.BoldOutline;

    public static IReadOnlyList<LegacySceneNameVisualLine> BuildNameLines(string? names, bool exploreFirstLine)
    {
        if (string.IsNullOrEmpty(names))
            return Array.Empty<LegacySceneNameVisualLine>();

        var lines = new List<LegacySceneNameVisualLine>(Math.Min(MaxNameLines, 4));
        string rest = NormalizeLineBreaks(names);

        while (rest.Length > 0 && lines.Count < MaxNameLines)
        {
            rest = GetValidStr3(rest, out string segment);

            int lineIndex = lines.Count;
            lines.Add(new LegacySceneNameVisualLine(
                segment,
                lineIndex,
                DrawText: true,
                UseExploreColor: exploreFirstLine && lineIndex == 0));
        }

        return lines;
    }

    public static LegacySceneActorNameParts SplitActorNamePayload(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return new LegacySceneActorNameParts(string.Empty, string.Empty);

        string descUserName = GetValidStr3(raw, out string userName);
        return new LegacySceneActorNameParts(userName, descUserName);
    }

    public static float ResolveSingleLineNameX(float anchorX, float cachedNameOffset, float measuredHalfWidth)
    {
        float offset = cachedNameOffset > 0f ? cachedNameOffset : measuredHalfWidth;
        return anchorX - Math.Max(0f, offset);
    }

    private static string NormalizeLineBreaks(string text) =>
        text.Replace("\r\n", "\\").Replace('\r', '\\').Replace('\n', '\\');

    private static string GetValidStr3(string str, out string dest)
    {
        dest = string.Empty;
        if (string.IsNullOrEmpty(str))
            return string.Empty;

        int start = 0;
        while (start < str.Length && str[start] == '\\')
            start++;

        if (start >= str.Length)
            return string.Empty;

        int delimiter = str.IndexOf('\\', start);
        if (delimiter < 0)
        {
            dest = str[start..];
            return string.Empty;
        }

        dest = str[start..delimiter];
        return delimiter + 1 < str.Length ? str[(delimiter + 1)..] : string.Empty;
    }
}
