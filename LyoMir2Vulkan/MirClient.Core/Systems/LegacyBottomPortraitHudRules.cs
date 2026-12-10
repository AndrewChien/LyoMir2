namespace MirClient.Core.Systems;

public enum LegacyBottomPortraitHudArchive
{
    WMain,
    Magic10
}

public enum LegacyBottomPortraitHudDrawMode
{
    SourceRect,
    LegacyBlendSprite
}

public enum LegacyBottomPortraitHudLayerKind
{
    WarriorLowLevelBackground,
    WarriorLowLevelHpFill,
    NormalHpFill,
    NormalMpFill,
    DragonTransformFirst,
    DragonTransformSecond,
    DragonTransformThird
}

public readonly record struct LegacyBottomPortraitHudTextureSize(int Width, int Height)
{
    public bool IsAvailable => Width > 0 && Height > 0;
}

public readonly record struct LegacyBottomPortraitHudTextureSet(
    LegacyBottomPortraitHudTextureSize Normal,
    LegacyBottomPortraitHudTextureSize WarriorLowLevelBackground,
    LegacyBottomPortraitHudTextureSize WarriorLowLevelFill);

public readonly record struct LegacyBottomPortraitHudDraw(
    int Order,
    LegacyBottomPortraitHudLayerKind Kind,
    LegacyBottomPortraitHudArchive Archive,
    int ImageIndex,
    LegacyBottomPortraitHudDrawMode Mode,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public static class LegacyBottomPortraitHudRules
{
    public const int NormalHpOrder = 0;
    public const int NormalMpOrder = 1;
    public const int WarriorLowLevelBackgroundOrder = 0;
    public const int WarriorLowLevelHpFillOrder = 1;
    public const int DragonTransformFirstOrder = 2;
    public const int DragonTransformSecondOrder = 3;
    public const int DragonTransformThirdOrder = 4;

    public static bool ShouldDraw(int maxHp, int maxMp) =>
        LegacyBottomVitalHudRules.ShouldDraw(maxHp, maxMp);

    public static LegacyBottomPortraitHudDraw[] BuildDrawPlan(
        int screenHeight,
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        int job,
        int level,
        int status,
        int dragonFrameIndex,
        LegacyBottomPortraitHudTextureSet textures)
    {
        if (!ShouldDraw(maxHp, maxMp))
            return [];

        if (LegacyBottomVitalHudRules.ResolveBranch(job, level) == LegacyBottomVitalHudBranch.WarriorLowLevel)
            return BuildWarriorLowLevelPlan(screenHeight, hp, maxHp, textures);

        return BuildNormalPlan(screenHeight, hp, maxHp, mp, maxMp, status, job, level, dragonFrameIndex, textures);
    }

    private static LegacyBottomPortraitHudDraw[] BuildWarriorLowLevelPlan(
        int screenHeight,
        int hp,
        int maxHp,
        LegacyBottomPortraitHudTextureSet textures)
    {
        var draws = new List<LegacyBottomPortraitHudDraw>(2);

        if (textures.WarriorLowLevelBackground.IsAvailable &&
            LegacyBottomVitalHudRules.TryBuildWarriorLowLevelBackgroundCrop(
                textures.WarriorLowLevelBackground.Width,
                textures.WarriorLowLevelBackground.Height,
                screenHeight,
                out LegacyBottomVitalHudCrop background))
        {
            draws.Add(FromVitalCrop(
                WarriorLowLevelBackgroundOrder,
                LegacyBottomPortraitHudLayerKind.WarriorLowLevelBackground,
                background));
        }

        if (textures.WarriorLowLevelFill.IsAvailable &&
            LegacyBottomVitalHudRules.TryBuildWarriorLowLevelHpFillCrop(
                textures.WarriorLowLevelFill.Width,
                textures.WarriorLowLevelFill.Height,
                screenHeight,
                hp,
                maxHp,
                out LegacyBottomVitalHudCrop fill))
        {
            draws.Add(FromVitalCrop(
                WarriorLowLevelHpFillOrder,
                LegacyBottomPortraitHudLayerKind.WarriorLowLevelHpFill,
                fill));
        }

        return draws.ToArray();
    }

    private static LegacyBottomPortraitHudDraw[] BuildNormalPlan(
        int screenHeight,
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        int status,
        int job,
        int level,
        int dragonFrameIndex,
        LegacyBottomPortraitHudTextureSet textures)
    {
        if (!textures.Normal.IsAvailable)
            return [];

        var draws = new List<LegacyBottomPortraitHudDraw>(5);

        if (LegacyBottomVitalHudRules.TryBuildNormalHpCrop(
                textures.Normal.Width,
                textures.Normal.Height,
                screenHeight,
                hp,
                maxHp,
                out LegacyBottomVitalHudCrop hpCrop))
        {
            draws.Add(FromVitalCrop(
                NormalHpOrder,
                LegacyBottomPortraitHudLayerKind.NormalHpFill,
                hpCrop));
        }

        if (LegacyBottomVitalHudRules.TryBuildNormalMpCrop(
                textures.Normal.Width,
                textures.Normal.Height,
                screenHeight,
                mp,
                maxMp,
                out LegacyBottomVitalHudCrop mpCrop))
        {
            draws.Add(FromVitalCrop(
                NormalMpOrder,
                LegacyBottomPortraitHudLayerKind.NormalMpFill,
                mpCrop));
        }

        if (LegacyBottomDragonTransformHudRules.ShouldDraw(maxHp, maxMp, status, job, level))
        {
            LegacyBottomDragonTransformHudOverlay[] overlays =
                LegacyBottomDragonTransformHudRules.GetOverlays(screenHeight, dragonFrameIndex);
            if (overlays.Length >= 3)
            {
                draws.Add(FromDragonOverlay(
                    DragonTransformFirstOrder,
                    LegacyBottomPortraitHudLayerKind.DragonTransformFirst,
                    overlays[0]));
                draws.Add(FromDragonOverlay(
                    DragonTransformSecondOrder,
                    LegacyBottomPortraitHudLayerKind.DragonTransformSecond,
                    overlays[1]));
                draws.Add(FromDragonOverlay(
                    DragonTransformThirdOrder,
                    LegacyBottomPortraitHudLayerKind.DragonTransformThird,
                    overlays[2]));
            }
        }

        return draws.ToArray();
    }

    private static LegacyBottomPortraitHudDraw FromVitalCrop(
        int order,
        LegacyBottomPortraitHudLayerKind kind,
        LegacyBottomVitalHudCrop crop) =>
        new(
            order,
            kind,
            LegacyBottomPortraitHudArchive.WMain,
            crop.ImageIndex,
            LegacyBottomPortraitHudDrawMode.SourceRect,
            crop.SourceLeft,
            crop.SourceTop,
            crop.SourceWidth,
            crop.SourceHeight,
            crop.DestinationX,
            crop.DestinationY);

    private static LegacyBottomPortraitHudDraw FromDragonOverlay(
        int order,
        LegacyBottomPortraitHudLayerKind kind,
        LegacyBottomDragonTransformHudOverlay overlay) =>
        new(
            order,
            kind,
            LegacyBottomPortraitHudArchive.Magic10,
            overlay.ImageIndex,
            LegacyBottomPortraitHudDrawMode.LegacyBlendSprite,
            0,
            0,
            0,
            0,
            overlay.X,
            overlay.Y);
}
