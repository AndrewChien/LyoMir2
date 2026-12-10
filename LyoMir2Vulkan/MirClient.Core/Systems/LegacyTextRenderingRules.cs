namespace MirClient.Core.Systems;

public enum LegacyTextDrawMode
{
    Plain,
    Shadow,
    BoldOutline,
    BoldOutlineInRect
}

public readonly record struct LegacyTextDrawPass(
    int OffsetX,
    int OffsetY,
    bool Foreground);

public static class LegacyTextRenderingRules
{
    public const string DefaultFontName = "宋体";
    public const int DefaultFontSize = 9;
    public const int DefaultFontStyleValue = 0;
    public const int DefaultFontSizeDip = 12;
    public const int DefaultLineHeight = 14;
    public const int TextWidthAPlainCharWidth = 6;
    public const int TextHeightAPlainHeight = 12;
    public const int ShadowOffsetX = 1;
    public const int ShadowOffsetY = 1;

    public const int FontBorderColor = 0x080808;
    public const int ClBlack = 0x000000;
    public const int ClWhite = 0xFFFFFF;
    public const int ClSilver = 0xC0C0C0;
    public const int ClRed = 0x0000FF;
    public const int ClGreen = 0x008000;
    public const int ClLime = 0x00FF00;

    private static readonly LegacyTextDrawPass[] PlainPasses =
    [
        new(0, 0, Foreground: true)
    ];

    private static readonly LegacyTextDrawPass[] ShadowPasses =
    [
        new(ShadowOffsetX, ShadowOffsetY, Foreground: false),
        new(0, 0, Foreground: true)
    ];

    private static readonly LegacyTextDrawPass[] BoldOutlinePasses =
    [
        new(-1, 0, Foreground: false),
        new(1, 0, Foreground: false),
        new(0, -1, Foreground: false),
        new(0, 1, Foreground: false),
        new(0, 0, Foreground: true)
    ];

    private static readonly LegacyTextDrawPass[] BoldOutlineInRectPasses =
    [
        new(-1, -1, Foreground: false),
        new(-1, 1, Foreground: false),
        new(1, -1, Foreground: false),
        new(1, 1, Foreground: false),
        new(-1, 0, Foreground: false),
        new(1, 0, Foreground: false),
        new(0, -1, Foreground: false),
        new(0, 1, Foreground: false),
        new(0, 0, Foreground: true)
    ];

    public static IReadOnlyList<LegacyTextDrawPass> GetDrawPasses(LegacyTextDrawMode mode) =>
        mode switch
        {
            LegacyTextDrawMode.Plain => PlainPasses,
            LegacyTextDrawMode.Shadow => ShadowPasses,
            LegacyTextDrawMode.BoldOutline => BoldOutlinePasses,
            LegacyTextDrawMode.BoldOutlineInRect => BoldOutlineInRectPasses,
            _ => PlainPasses
        };

    public static LegacyTextDrawMode ResolveDrawMode(bool boldOutline, bool drawShadow)
    {
        if (boldOutline)
            return LegacyTextDrawMode.BoldOutline;

        return drawShadow ? LegacyTextDrawMode.Shadow : LegacyTextDrawMode.Plain;
    }

    public static int MeasureTextWidthA(
        string? text,
        bool bold,
        int fontSize,
        Func<string, int> fallbackMeasureTextWidth,
        int? legacyAnsiLength = null)
    {
        ArgumentNullException.ThrowIfNull(fallbackMeasureTextWidth);

        string safeText = text ?? string.Empty;
        if (fontSize == DefaultFontSize && !bold)
        {
            int length = Math.Max(0, legacyAnsiLength ?? safeText.Length);
            return length * TextWidthAPlainCharWidth;
        }

        return Math.Max(0, fallbackMeasureTextWidth(safeText));
    }

    public static int MeasureTextHeightA(
        string? text,
        bool bold,
        int fontSize,
        Func<string, int> fallbackMeasureTextHeight)
    {
        ArgumentNullException.ThrowIfNull(fallbackMeasureTextHeight);

        string safeText = text ?? string.Empty;
        if (fontSize == DefaultFontSize && !bold)
            return TextHeightAPlainHeight;

        return Math.Max(0, fallbackMeasureTextHeight(safeText));
    }
}
