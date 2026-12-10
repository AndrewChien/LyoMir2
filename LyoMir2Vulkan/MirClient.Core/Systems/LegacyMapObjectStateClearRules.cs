namespace MirClient.Core.Systems;

public readonly record struct LegacyMapObjectStateClearDecision(
    bool ClearNameDrawList,
    bool ClearCorpseMarkers,
    bool ClearMoveTimingStates,
    bool ClearAutoHitTarget,
    bool ClearSelectedTarget,
    bool ResetTargetingCycleState,
    bool ClearTooltip,
    bool CancelAutoMove,
    bool ClearPendingPickup,
    bool ClearAutoDigSit,
    bool ClearAutoPlayRoutePath,
    bool ResetAutoPlayRuntimeTargets,
    bool ClearAutoPlayHudText,
    bool ClearActorFrameRuntimeStates,
    bool ClearLegacyEffectTriggerStates,
    bool ClearSpeechBubbles,
    bool ClearScreenShake);

public static class LegacyMapObjectStateClearRules
{
    public static LegacyMapObjectStateClearDecision Resolve() =>
        new(
            ClearNameDrawList: true,
            ClearCorpseMarkers: true,
            ClearMoveTimingStates: true,
            ClearAutoHitTarget: true,
            ClearSelectedTarget: true,
            ResetTargetingCycleState: true,
            ClearTooltip: true,
            CancelAutoMove: true,
            ClearPendingPickup: true,
            ClearAutoDigSit: true,
            ClearAutoPlayRoutePath: true,
            ResetAutoPlayRuntimeTargets: true,
            ClearAutoPlayHudText: true,
            ClearActorFrameRuntimeStates: true,
            ClearLegacyEffectTriggerStates: true,
            ClearSpeechBubbles: true,
            ClearScreenShake: true);
}
