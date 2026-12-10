namespace MirClient.Core.Systems;

public enum LegacyBottomSpecialHudCropKind
{
    HeroEnergyFill,
    VigourBackground,
    VigourFill
}

public readonly record struct LegacyBottomSpecialHudCrop(
    LegacyBottomSpecialHudCropKind Kind,
    int ImageIndex,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public enum LegacyBottomSpecialHudHitKind
{
    HeroEnergy,
    HeroGlory
}

public readonly record struct LegacyBottomSpecialHudHitRect(
    LegacyBottomSpecialHudHitKind Kind,
    int X,
    int Y,
    int Width,
    int Height)
{
    public int RightExclusive => X + Width;
    public int BottomExclusive => Y + Height;

    public bool Contains(int x, int y) =>
        x >= X && x < RightExclusive && y >= Y && y < BottomExclusive;
}

public readonly record struct LegacyBottomSpecialHudLayout(
    LegacyBottomHeroEnergyLayout? HeroEnergy,
    LegacyBottomHeroGloryLayout? HeroGlory,
    LegacyBottomHudTextLine? HeroGloryText,
    LegacyBottomSeriesSkillHudLayout? SeriesSkill,
    LegacyBottomVigourHudLayout? Vigour,
    LegacyBottomDragonTransformHudOverlay[] DragonTransformOverlays);

public static class LegacyBottomSpecialHudRules
{
    public const int SeriesSkillReadyFlashIntervalMs = LegacyBottomHeroHudRules.SeriesSkillReadyFlashIntervalMs;
    public const bool HeroEnergyHasOldMouseHint = false;
    public const bool HeroGloryHasOldMouseHint = false;
    public const bool HeroEnergyHasOldClickHandler = false;
    public const bool HeroGloryHasOldClickHandler = false;

    public static bool ShouldDrawHeroEnergy(int energy, int maxEnergy) =>
        LegacyBottomHeroHudRules.ShouldDrawHeroEnergy(energy, maxEnergy);

    public static LegacyBottomSpecialHudLayout BuildLayout(
        int screenWidth,
        int screenHeight,
        bool hasHero,
        int heroEnergy,
        int maxHeroEnergy,
        int heroGloryPoint,
        int seriesSkillCount,
        bool seriesSkillReady,
        int seriesSkillStep,
        bool seriesSkillReadyFlashOn,
        int maxHitPoint,
        int maxHp,
        int maxMp,
        int status,
        int job,
        int level,
        int dragonTransformFrameIndex)
    {
        LegacyBottomHeroEnergyLayout? heroEnergyLayout =
            hasHero && ShouldDrawHeroEnergy(heroEnergy, maxHeroEnergy)
                ? GetHeroEnergyLayout(screenWidth, screenHeight)
                : null;
        LegacyBottomHeroGloryLayout? heroGloryLayout =
            hasHero ? GetHeroGloryLayout(screenWidth, screenHeight) : null;
        LegacyBottomHudTextLine? heroGloryText =
            hasHero ? BuildHeroGloryLine(heroGloryPoint, screenWidth, screenHeight) : null;

        LegacyBottomSeriesSkillHudLayout? seriesLayout =
            TryGetSeriesSkillHudLayout(
                seriesSkillCount,
                screenWidth,
                screenHeight,
                seriesSkillReady,
                seriesSkillStep,
                seriesSkillReadyFlashOn,
                out LegacyBottomSeriesSkillHudLayout resolvedSeries)
                ? resolvedSeries
                : null;

        LegacyBottomVigourHudLayout? vigourLayout =
            LegacyBottomVigourHudRules.ShouldDraw(maxHitPoint)
                ? LegacyBottomVigourHudRules.GetLayout(screenHeight)
                : null;

        LegacyBottomDragonTransformHudOverlay[] dragonOverlays =
            LegacyBottomDragonTransformHudRules.ShouldDraw(maxHp, maxMp, status, job, level)
                ? LegacyBottomDragonTransformHudRules.GetOverlays(screenHeight, dragonTransformFrameIndex)
                : [];

        return new LegacyBottomSpecialHudLayout(
            heroEnergyLayout,
            heroGloryLayout,
            heroGloryText,
            seriesLayout,
            vigourLayout,
            dragonOverlays);
    }

    public static int ResolveHeroEnergyFlashIntervalMs(int energyType) =>
        LegacyBottomHeroHudRules.ResolveHeroEnergyFlashIntervalMs(energyType);

    public static LegacyBottomHeroEnergyLayout GetHeroEnergyLayout(int screenWidth, int screenHeight) =>
        LegacyBottomHeroHudRules.GetHeroEnergyLayout(screenWidth, screenHeight);

    public static LegacyBottomSpecialHudHitRect GetHeroEnergyHitRect(int screenWidth, int screenHeight, int width, int height)
    {
        LegacyBottomHeroEnergyLayout layout = GetHeroEnergyLayout(screenWidth, screenHeight);
        return new LegacyBottomSpecialHudHitRect(
            LegacyBottomSpecialHudHitKind.HeroEnergy,
            layout.BackgroundX,
            layout.BackgroundY,
            Math.Max(0, width),
            Math.Max(0, height));
    }

    public static bool TryBuildHeroEnergyFillCrop(
        int textureWidth,
        int textureHeight,
        int screenWidth,
        int screenHeight,
        int energy,
        int maxEnergy,
        bool flashOn,
        out LegacyBottomSpecialHudCrop crop)
    {
        int sourceTop = LegacyBottomHeroHudRules.GetHeroEnergyFillSourceTop(textureHeight, energy, maxEnergy);
        int sourceHeight = Math.Max(0, textureHeight - sourceTop);
        if (!ShouldDrawHeroEnergy(energy, maxEnergy) || textureWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomHeroEnergyLayout layout = GetHeroEnergyLayout(screenWidth, screenHeight);
        crop = new LegacyBottomSpecialHudCrop(
            LegacyBottomSpecialHudCropKind.HeroEnergyFill,
            LegacyBottomHeroHudRules.GetHeroEnergyFillImageIndex(flashOn),
            0,
            sourceTop,
            textureWidth,
            sourceHeight,
            layout.FillX,
            layout.FillY + sourceTop);
        return true;
    }

    public static LegacyBottomHeroGloryLayout GetHeroGloryLayout(int screenWidth, int screenHeight) =>
        LegacyBottomHeroHudRules.GetHeroGloryLayout(screenWidth, screenHeight);

    public static LegacyBottomSpecialHudHitRect GetHeroGloryHitRect(int screenWidth, int screenHeight, int width, int height)
    {
        LegacyBottomHeroGloryLayout layout = GetHeroGloryLayout(screenWidth, screenHeight);
        return new LegacyBottomSpecialHudHitRect(
            LegacyBottomSpecialHudHitKind.HeroGlory,
            layout.X,
            layout.Y,
            Math.Max(0, width),
            Math.Max(0, height));
    }

    public static LegacyBottomHudTextLine BuildHeroGloryLine(int gloryPoint, int screenWidth, int screenHeight) =>
        LegacyBottomHudTextRules.BuildHeroGloryLine(gloryPoint, screenWidth, screenHeight);

    public static bool TryBuildHeroEnergyHint(int mouseX, int mouseY, LegacyBottomSpecialHudHitRect rect, out LegacyBottomHudHint hint)
    {
        hint = default;
        return HeroEnergyHasOldMouseHint && rect.Kind == LegacyBottomSpecialHudHitKind.HeroEnergy && rect.Contains(mouseX, mouseY);
    }

    public static bool TryBuildHeroGloryHint(int mouseX, int mouseY, LegacyBottomSpecialHudHitRect rect, out LegacyBottomHudHint hint)
    {
        hint = default;
        return HeroGloryHasOldMouseHint && rect.Kind == LegacyBottomSpecialHudHitKind.HeroGlory && rect.Contains(mouseX, mouseY);
    }

    public static bool TryGetSeriesSkillHudLayout(
        int seriesSkillCount,
        int screenWidth,
        int screenHeight,
        bool seriesSkillReady,
        int seriesSkillStep,
        bool readyFlashOn,
        out LegacyBottomSeriesSkillHudLayout layout)
    {
        if (!LegacyBottomHeroHudRules.ShouldDrawSeriesSkillHud(seriesSkillCount))
        {
            layout = default;
            return false;
        }

        layout = LegacyBottomHeroHudRules.GetSeriesSkillHudLayout(
            screenWidth,
            screenHeight,
            seriesSkillReady,
            seriesSkillStep,
            readyFlashOn);
        return true;
    }

    public static bool TryBuildVigourBackgroundCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int maxHitPoint,
        out LegacyBottomSpecialHudCrop crop)
    {
        int sourceWidth = LegacyBottomVigourHudRules.GetCroppedWidth(textureWidth);
        if (!LegacyBottomVigourHudRules.ShouldDraw(maxHitPoint) || sourceWidth <= 0 || textureHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVigourHudLayout layout = LegacyBottomVigourHudRules.GetLayout(screenHeight);
        crop = new LegacyBottomSpecialHudCrop(
            LegacyBottomSpecialHudCropKind.VigourBackground,
            layout.BackgroundImageIndex,
            0,
            0,
            sourceWidth,
            textureHeight,
            layout.X,
            layout.Y);
        return true;
    }

    public static bool TryBuildVigourFillCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int hitPoint,
        int maxHitPoint,
        out LegacyBottomSpecialHudCrop crop)
    {
        if (!LegacyBottomVigourHudRules.TryBuildFillCrop(
                textureWidth,
                textureHeight,
                screenHeight,
                hitPoint,
                maxHitPoint,
                out LegacyBottomVigourHudFillCrop fillCrop))
        {
            crop = default;
            return false;
        }

        LegacyBottomVigourHudLayout layout = LegacyBottomVigourHudRules.GetLayout(screenHeight);
        crop = new LegacyBottomSpecialHudCrop(
            LegacyBottomSpecialHudCropKind.VigourFill,
            layout.FillImageIndex,
            0,
            fillCrop.SourceTop,
            fillCrop.SourceWidth,
            fillCrop.SourceHeight,
            fillCrop.DestinationX,
            fillCrop.DestinationY);
        return true;
    }

    public static bool AdvanceDragonTransformFrame(long nowMs, ref long lastTickMs, ref int frameIndex) =>
        LegacyBottomDragonTransformHudRules.AdvanceFrame(nowMs, ref lastTickMs, ref frameIndex);

    public static LegacyBottomDragonTransformHudOverlay[] GetDragonTransformOverlays(int screenHeight, int frameIndex) =>
        LegacyBottomDragonTransformHudRules.GetOverlays(screenHeight, frameIndex);
}
