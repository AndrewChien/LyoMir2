namespace MirClient.Core.Systems;

public static class LegacyBottomResourceHudRules
{
    public const int VitalTextForegroundTColor = LegacyBottomHudTextRules.ClWhite;
    public const int VitalTextBackgroundTColor = LegacyBottomHudTextRules.ClBlack;
    public const int MeterImageIndex = LegacyBottomMeterHudRules.MeterImageIndex;

    public static LegacyBottomHudTextLine[] BuildVitalTextLines(
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        int screenHeight) =>
        [
            LegacyBottomHudTextRules.BuildHpLine(hp, maxHp, screenHeight),
            LegacyBottomHudTextRules.BuildMpLine(mp, maxMp, screenHeight)
        ];

    public static LegacyBottomMeterHudCrop[] BuildMeterDraws(
        int textureWidth,
        int textureHeight,
        int screenWidth,
        int screenHeight,
        int exp,
        int maxExp,
        int weight,
        int maxWeight)
    {
        if (!LegacyBottomMeterHudRules.ShouldDraw(maxExp, maxWeight))
            return [];

        var draws = new List<LegacyBottomMeterHudCrop>(2);
        if (LegacyBottomMeterHudRules.TryBuildExperienceCrop(
                textureWidth,
                textureHeight,
                screenWidth,
                screenHeight,
                exp,
                maxExp,
                maxWeight,
                out LegacyBottomMeterHudCrop expCrop))
        {
            draws.Add(expCrop);
        }

        if (LegacyBottomMeterHudRules.TryBuildWeightCrop(
                textureWidth,
                textureHeight,
                screenWidth,
                screenHeight,
                weight,
                maxExp,
                maxWeight,
                out LegacyBottomMeterHudCrop weightCrop))
        {
            draws.Add(weightCrop);
        }

        return draws.ToArray();
    }
}
