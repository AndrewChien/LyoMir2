using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public readonly record struct LegacyDropItemNameLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacyDropItemTextRules
{
    public const int TextOffsetY = -23;
    public const int TextByteWidth = 6;
    public const int TextCenterBias = 6;
    public const int NormalForegroundRgb = 0xF0CAA6;
    public const int RareForegroundRgb = LegacyTextRenderingRules.ClRed;
    public const int OutlineRgb = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode DrawMode = LegacyTextDrawMode.BoldOutline;

    public static string NormalizeName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return string.Empty;

        int split = rawName.IndexOf('\\');
        string name = split >= 0 ? rawName[..split] : rawName;
        return name.Trim();
    }

    public static int GetLegacyAnsiByteLength(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : GbkEncoding.Instance.GetByteCount(text);

    public static int MeasureLegacyNameWidth(string? text) =>
        GetLegacyAnsiByteLength(text) * TextByteWidth;

    public static int GetNameX(int screenX, string? text, int? legacyAnsiByteLength = null)
    {
        int length = Math.Max(0, legacyAnsiByteLength ?? GetLegacyAnsiByteLength(text));
        return screenX - ((length >> 1) * TextByteWidth) + TextCenterBias;
    }

    public static int GetNameY(int screenY) => screenY + TextOffsetY;

    public static bool ShouldDrawName(
        bool showDropItems,
        bool showDropItemsFilter,
        bool rare,
        bool showName)
    {
        if (!showDropItems)
            return false;

        if (rare)
            return true;

        return !showDropItemsFilter || showName;
    }

    public static int GetForegroundTColor(bool rare) =>
        rare ? RareForegroundRgb : NormalForegroundRgb;

    public static bool TryBuildNameLine(
        string? rawName,
        int screenX,
        int screenY,
        bool showDropItems,
        bool showDropItemsFilter,
        bool rare,
        bool showName,
        out LegacyDropItemNameLine line)
    {
        line = default;
        string name = NormalizeName(rawName);
        if (name.Length == 0 || !ShouldDrawName(showDropItems, showDropItemsFilter, rare, showName))
            return false;

        line = new LegacyDropItemNameLine(
            name,
            GetNameX(screenX, name),
            GetNameY(screenY),
            GetForegroundTColor(rare),
            OutlineRgb,
            DrawMode);
        return true;
    }
}
