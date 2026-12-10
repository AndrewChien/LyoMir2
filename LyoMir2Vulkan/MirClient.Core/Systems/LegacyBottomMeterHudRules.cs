namespace MirClient.Core.Systems;

public enum LegacyBottomMeterHudKind
{
    Experience,
    Weight
}

public readonly record struct LegacyBottomMeterHudCrop(
    LegacyBottomMeterHudKind Kind,
    int ImageIndex,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public static class LegacyBottomMeterHudRules
{
    public const int MeterImageIndex = 7;

    public static bool ShouldDraw(int maxExp, int maxWeight) =>
        maxExp > 0 && maxWeight > 0;

    public static int GetSourceWidth(int textureWidth, int value, int maxValue)
    {
        if (textureWidth <= 0 || value <= 0 || maxValue <= 0)
            return 0;

        int width = (int)Math.Round(textureWidth * (value / (double)maxValue));
        return Math.Clamp(width, 0, textureWidth);
    }

    public static bool TryBuildExperienceCrop(
        int textureWidth,
        int textureHeight,
        int screenWidth,
        int screenHeight,
        int exp,
        int maxExp,
        int maxWeight,
        out LegacyBottomMeterHudCrop crop) =>
        TryBuildCrop(
            LegacyBottomMeterHudKind.Experience,
            textureWidth,
            textureHeight,
            LegacyBottomHudTextRules.GetExpMeterRect(screenWidth, screenHeight),
            exp,
            maxExp,
            maxExp,
            maxWeight,
            out crop);

    public static bool TryBuildWeightCrop(
        int textureWidth,
        int textureHeight,
        int screenWidth,
        int screenHeight,
        int weight,
        int maxExp,
        int maxWeight,
        out LegacyBottomMeterHudCrop crop) =>
        TryBuildCrop(
            LegacyBottomMeterHudKind.Weight,
            textureWidth,
            textureHeight,
            LegacyBottomHudTextRules.GetWeightMeterRect(screenWidth, screenHeight),
            weight,
            maxWeight,
            maxExp,
            maxWeight,
            out crop);

    private static bool TryBuildCrop(
        LegacyBottomMeterHudKind kind,
        int textureWidth,
        int textureHeight,
        LegacyBottomHudMeterRect rect,
        int value,
        int maxValue,
        int maxExp,
        int maxWeight,
        out LegacyBottomMeterHudCrop crop)
    {
        int sourceWidth = GetSourceWidth(textureWidth, value, maxValue);
        if (!ShouldDraw(maxExp, maxWeight) || sourceWidth <= 0 || textureHeight <= 0)
        {
            crop = default;
            return false;
        }

        crop = new LegacyBottomMeterHudCrop(
            kind,
            MeterImageIndex,
            0,
            0,
            sourceWidth,
            textureHeight,
            rect.X,
            rect.Y);
        return true;
    }
}
