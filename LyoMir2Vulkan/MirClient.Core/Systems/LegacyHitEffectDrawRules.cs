namespace MirClient.Core.Systems;

public enum LegacyHumanOverlayDrawStep
{
    StateEffects,
    StallFront,
    SpellBodyEffect,
    HitEffect,
    WeaponBreakEffect
}

public enum LegacyHumanDrawStep
{
    WingBack,
    WeaponBack,
    Body,
    Hair,
    WeaponFront,
    WingFront,
    StateEffects,
    StallFront,
    SpellBodyEffect,
    HitEffect,
    WeaponBreakEffect
}

public enum LegacySceneHitEffectDrawStep
{
    Actors,
    LoopGroundEffects,
    GroundHitEffects,
    LegacyNormalDrawEffects,
    LegacyMapEffects,
    ActorBoundHitEffects,
    TopMagicEffects,
    TopMapMagicEffects,
    ScreenEffects,
    StruckEffects
}

public enum LegacyHitEffectLifetimeKind
{
    TimedGroundEffect,
    TimedActorBoundEffect,
    TimedStruckEffect,
    LoopGroundEffect,
    LoopScreenEffect
}

public static class LegacyHitEffectDrawRules
{
    public const long LoopEffectKeepAliveMs = 3000;

    private static readonly LegacyHumanOverlayDrawStep[] HumanOverlayOrder =
    [
        LegacyHumanOverlayDrawStep.StateEffects,
        LegacyHumanOverlayDrawStep.StallFront,
        LegacyHumanOverlayDrawStep.SpellBodyEffect,
        LegacyHumanOverlayDrawStep.HitEffect,
        LegacyHumanOverlayDrawStep.WeaponBreakEffect
    ];

    private static readonly LegacySceneHitEffectDrawStep[] SceneOrder =
    [
        LegacySceneHitEffectDrawStep.Actors,
        LegacySceneHitEffectDrawStep.LoopGroundEffects,
        LegacySceneHitEffectDrawStep.GroundHitEffects,
        LegacySceneHitEffectDrawStep.LegacyNormalDrawEffects,
        LegacySceneHitEffectDrawStep.LegacyMapEffects,
        LegacySceneHitEffectDrawStep.ActorBoundHitEffects,
        LegacySceneHitEffectDrawStep.TopMagicEffects,
        LegacySceneHitEffectDrawStep.TopMapMagicEffects,
        LegacySceneHitEffectDrawStep.ScreenEffects,
        LegacySceneHitEffectDrawStep.StruckEffects
    ];

    public static IReadOnlyList<LegacyHumanOverlayDrawStep> GetHumanOverlayOrder() => HumanOverlayOrder;

    public static LegacyHumanDrawStep[] BuildHumanDrawOrder(bool weaponBeforeBody)
    {
        return weaponBeforeBody
            ?
            [
                LegacyHumanDrawStep.WingBack,
                LegacyHumanDrawStep.WeaponBack,
                LegacyHumanDrawStep.Body,
                LegacyHumanDrawStep.Hair,
                LegacyHumanDrawStep.WingFront,
                LegacyHumanDrawStep.StateEffects,
                LegacyHumanDrawStep.StallFront,
                LegacyHumanDrawStep.SpellBodyEffect,
                LegacyHumanDrawStep.HitEffect,
                LegacyHumanDrawStep.WeaponBreakEffect
            ]
            :
            [
                LegacyHumanDrawStep.WingBack,
                LegacyHumanDrawStep.Body,
                LegacyHumanDrawStep.Hair,
                LegacyHumanDrawStep.WeaponFront,
                LegacyHumanDrawStep.WingFront,
                LegacyHumanDrawStep.StateEffects,
                LegacyHumanDrawStep.StallFront,
                LegacyHumanDrawStep.SpellBodyEffect,
                LegacyHumanDrawStep.HitEffect,
                LegacyHumanDrawStep.WeaponBreakEffect
            ];
    }

    public static bool ShouldDrawHumanLayerWhenBodySurfaceMissing(LegacyHumanDrawStep step) =>
        step != LegacyHumanDrawStep.Body;

    public static IReadOnlyList<LegacySceneHitEffectDrawStep> GetSceneOrder() => SceneOrder;

    public static bool ShouldExpireTimedEffect(long nowMs, long startMs, int frames, int frameTimeMs)
    {
        if (frames <= 0 || frameTimeMs <= 0)
            return true;

        if (startMs <= 0)
            startMs = nowMs;

        long durationMs = (long)frames * frameTimeMs;
        return durationMs > 0 && nowMs - startMs >= durationMs;
    }

    public static bool ShouldExpireLegacyEffectAfterBoundary(long nowMs, long startMs, int frames, int frameTimeMs)
    {
        if (frames <= 0 || frameTimeMs <= 0)
            return true;

        if (startMs <= 0)
            startMs = nowMs;

        long durationMs = (long)frames * frameTimeMs;
        return durationMs > 0 && nowMs - startMs > durationMs;
    }

    public static bool ShouldExpireLoopEffect(long nowMs, long lastSeenMs) =>
        lastSeenMs > 0 && nowMs - lastSeenMs > LoopEffectKeepAliveMs;
}
