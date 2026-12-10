namespace MirClient.Core.Effects;

public readonly record struct LegacyHeroCharEffect(
    int Id,
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs,
    int TargetActorId,
    long StartMs);

public readonly record struct LegacyHeroCharEffectPrototype(
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs);

public static class LegacyHeroCharEffectRules
{
    public const int WsjAttackPrimaryStartIndex = 290;
    public const int WsjAttackPrimaryFrames = 10;
    public const int WsjAttackPrimaryFrameTimeMs = 80;
    public const int WsjAttackSecondaryStartIndex = 420;
    public const int WsjAttackSecondaryFrames = 16;
    public const int WsjAttackSecondaryFrameTimeMs = 75;
    public const int WtjAttackStartIndex = 460;
    public const int WtjAttackFrames = 10;
    public const int WtjAttackFrameTimeMs = 80;
    public const int SpecialSkillStartIndex = 3990;
    public const int SpecialSkillFrames = 15;
    public const int SpecialSkillFrameTimeMs = 70;
    public const int DragonLightingStartIndex = 60;
    public const int DragonLightingFrames = 20;
    public const int DragonLightingFrameTimeMs = 100;

    public static MagicEffectArchiveRef WsjWtjAttackArchive { get; } = new(MagicEffectArchiveKind.Magic4);
    public static MagicEffectArchiveRef SpecialSkillArchive { get; } = new(MagicEffectArchiveKind.CboEffect);
    public static MagicEffectArchiveRef DragonLightingArchive { get; } = new(MagicEffectArchiveKind.Dragon);

    public static LegacyHeroCharEffectPrototype WsjAttackPrimary { get; } = new(
        WsjWtjAttackArchive,
        WsjAttackPrimaryStartIndex,
        WsjAttackPrimaryFrames,
        WsjAttackPrimaryFrameTimeMs);

    public static LegacyHeroCharEffectPrototype WsjAttackSecondary { get; } = new(
        WsjWtjAttackArchive,
        WsjAttackSecondaryStartIndex,
        WsjAttackSecondaryFrames,
        WsjAttackSecondaryFrameTimeMs);

    public static LegacyHeroCharEffectPrototype WtjAttack { get; } = new(
        WsjWtjAttackArchive,
        WtjAttackStartIndex,
        WtjAttackFrames,
        WtjAttackFrameTimeMs);

    public static LegacyHeroCharEffectPrototype SpecialSkill { get; } = new(
        SpecialSkillArchive,
        SpecialSkillStartIndex,
        SpecialSkillFrames,
        SpecialSkillFrameTimeMs);

    public static LegacyHeroCharEffectPrototype DragonLighting { get; } = new(
        DragonLightingArchive,
        DragonLightingStartIndex,
        DragonLightingFrames,
        DragonLightingFrameTimeMs);

    public static bool TryResolveImageIndex(LegacyHeroCharEffect effect, long nowMs, out int imageIndex)
    {
        imageIndex = 0;
        if (effect.Id <= 0 || effect.Frames <= 0 || effect.FrameTimeMs <= 0 || effect.TargetActorId == 0)
            return false;

        if (!LegacyTimedEffectFrameRules.TryResolveFrame(effect.StartMs, effect.Frames, effect.FrameTimeMs, nowMs, out int effectFrame))
            return false;

        imageIndex = effect.StartIndex + effectFrame;
        return true;
    }
}
