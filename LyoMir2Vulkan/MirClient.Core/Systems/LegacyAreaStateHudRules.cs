namespace MirClient.Core.Systems;

public readonly record struct LegacyAreaStateHudTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyAreaStateHudIcon(
    int Bit,
    int ImageIndex,
    int X,
    int Y,
    int Width);

public static class LegacyAreaStateHudRules
{
    public const int AreaStateIconBaseImageIndex = 150;
    public const int AreaStateIconBitCount = 2;
    public const int SiegeAreaBitMask = 4;
    public const string SiegeAreaText = "攻城区域";
    public const int SiegeAreaTextX = 0;
    public const int SiegeAreaTextY = 0;
    public const int IconY = 0;
    public const int ForegroundTColor = LegacyTextRenderingRules.ClWhite;
    public const int BackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.BoldOutline;

    public static bool ShouldDrawSiegeAreaText(int areaStateValue) =>
        (areaStateValue & SiegeAreaBitMask) != 0;

    public static LegacyAreaStateHudTextLine BuildSiegeAreaTextLine() =>
        new(
            SiegeAreaText,
            SiegeAreaTextX,
            SiegeAreaTextY,
            ForegroundTColor,
            BackgroundTColor,
            TextDrawMode);

    public static IReadOnlyList<LegacyAreaStateHudIcon> BuildIconDraws(
        int areaStateValue,
        int screenWidth,
        Func<int, int?> getImageWidth)
    {
        ArgumentNullException.ThrowIfNull(getImageWidth);

        List<LegacyAreaStateHudIcon> icons = new(AreaStateIconBitCount);
        int consumedWidth = 0;
        for (int bit = 0; bit < AreaStateIconBitCount; bit++)
        {
            if ((areaStateValue & (1 << bit)) == 0)
                continue;

            int imageIndex = AreaStateIconBaseImageIndex + bit;
            int? imageWidth = getImageWidth(imageIndex);
            if (imageWidth is not > 0)
                continue;

            consumedWidth += imageWidth.Value;
            icons.Add(new(
                bit,
                imageIndex,
                screenWidth - consumedWidth,
                IconY,
                imageWidth.Value));
        }

        return icons;
    }
}
