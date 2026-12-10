namespace MirClient.Core.Systems;

public readonly record struct LegacyBottomHeroEnergyLayout(
    int BackgroundImageIndex,
    int FillOnImageIndex,
    int FillOffImageIndex,
    int BackgroundX,
    int BackgroundY,
    int FillX,
    int FillY);

public readonly record struct LegacyBottomHeroGloryLayout(
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyBottomSeriesSkillHudLayout(
    int ImageIndex,
    int X,
    int Y);

public static class LegacyBottomHeroHudRules
{
    public const int HeroEnergyBackgroundImageIndex = 1127;
    public const int HeroEnergyFillOnImageIndex = 1128;
    public const int HeroEnergyFillOffImageIndex = 1129;
    public const int HeroEnergyBackgroundRightInset = 197;
    public const int HeroEnergyBackgroundYFromBottom = 165;
    public const int HeroEnergyFillRightInset = 195;
    public const int HeroEnergyFillYFromBottom = 131;

    public const int HeroGloryButtonImageIndex = 62;
    public const int HeroGloryButtonRightInset = 79;
    public const int HeroGloryButtonYFromBottom = 99;

    public const int SeriesSkillDefaultImageIndex = 1120;
    public const int SeriesSkillReadyBaseImageIndex = 1119;
    public const int SeriesSkillRightInset = 195;
    public const int SeriesSkillYFromBottom = 150;
    public const int SeriesSkillReadyFlashIntervalMs = 350;

    public static bool ShouldDrawHeroEnergy(int energy, int maxEnergy) =>
        energy > 0 && maxEnergy > 0;

    public static int ResolveHeroEnergyFlashIntervalMs(int energyType) =>
        energyType switch
        {
            1 => 400,
            2 => 150,
            _ => 0
        };

    public static LegacyBottomHeroEnergyLayout GetHeroEnergyLayout(int screenWidth, int screenHeight) =>
        new(
            HeroEnergyBackgroundImageIndex,
            HeroEnergyFillOnImageIndex,
            HeroEnergyFillOffImageIndex,
            screenWidth - HeroEnergyBackgroundRightInset,
            screenHeight - HeroEnergyBackgroundYFromBottom,
            screenWidth - HeroEnergyFillRightInset,
            screenHeight - HeroEnergyFillYFromBottom);

    public static int GetHeroEnergyFillImageIndex(bool flashOn) =>
        flashOn ? HeroEnergyFillOnImageIndex : HeroEnergyFillOffImageIndex;

    public static int GetHeroEnergyFillSourceTop(int fillHeight, int energy, int maxEnergy)
    {
        if (fillHeight <= 0 || energy <= 0 || maxEnergy <= 0)
            return Math.Max(0, fillHeight);

        int safeEnergy = Math.Clamp(energy, 0, maxEnergy);
        int sourceTop = (int)Math.Round(fillHeight / (double)maxEnergy * (maxEnergy - safeEnergy));
        return Math.Clamp(sourceTop, 0, fillHeight);
    }

    public static LegacyBottomHeroGloryLayout GetHeroGloryLayout(int screenWidth, int screenHeight) =>
        new(
            HeroGloryButtonImageIndex,
            screenWidth - HeroGloryButtonRightInset,
            screenHeight - HeroGloryButtonYFromBottom);

    public static bool ShouldDrawSeriesSkillHud(int seriesSkillCount) =>
        seriesSkillCount > 0;

    public static LegacyBottomSeriesSkillHudLayout GetSeriesSkillHudLayout(
        int screenWidth,
        int screenHeight,
        bool seriesSkillReady,
        int seriesSkillStep,
        bool readyFlashOn)
    {
        int imageIndex = ResolveSeriesSkillImageIndex(seriesSkillReady, seriesSkillStep, readyFlashOn);
        return new(
            imageIndex,
            screenWidth - SeriesSkillRightInset,
            screenHeight - SeriesSkillYFromBottom);
    }

    public static int ResolveSeriesSkillImageIndex(bool seriesSkillReady, int seriesSkillStep, bool readyFlashOn)
    {
        if (!seriesSkillReady || seriesSkillStep <= 0)
            return SeriesSkillDefaultImageIndex;

        int step = Math.Min(3, Math.Max(0, seriesSkillStep));
        return SeriesSkillReadyBaseImageIndex + (step * 2) + (readyFlashOn ? 1 : 0);
    }
}
