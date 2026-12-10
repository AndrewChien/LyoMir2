namespace MirClient.Core.Systems;

public readonly record struct LegacyActorRuntimeReferenceClearDecision(
    bool ClearSelectedTarget,
    bool ClearAutoHitTarget,
    bool ClearAutoPlayTarget,
    bool ClearAutoPlayHudText,
    bool ClearAutoDigSit,
    bool CancelAutoMove,
    bool ClearTooltip);

public static class LegacyActorRuntimeReferenceClearRules
{
    public static LegacyActorRuntimeReferenceClearDecision Resolve(
        int deletedRecogId,
        int selectedRecogId,
        int autoHitTargetRecogId,
        int autoPlayTargetRecogId,
        int autoDigSitTargetRecogId,
        bool tooltipVisible)
    {
        if (deletedRecogId == 0)
            return default;

        bool clearSelectedTarget = selectedRecogId == deletedRecogId;
        bool clearAutoHitTarget = autoHitTargetRecogId == deletedRecogId;
        bool clearAutoPlayTarget = autoPlayTargetRecogId == deletedRecogId;
        bool clearAutoDigSit = autoDigSitTargetRecogId == deletedRecogId;
        bool cancelAutoMove = clearAutoHitTarget || clearAutoPlayTarget || clearAutoDigSit;
        bool clearTooltip = tooltipVisible &&
                            (clearSelectedTarget ||
                             clearAutoHitTarget ||
                             clearAutoPlayTarget ||
                             clearAutoDigSit);

        return new LegacyActorRuntimeReferenceClearDecision(
            ClearSelectedTarget: clearSelectedTarget,
            ClearAutoHitTarget: clearAutoHitTarget,
            ClearAutoPlayTarget: clearAutoPlayTarget,
            ClearAutoPlayHudText: clearAutoPlayTarget,
            ClearAutoDigSit: clearAutoDigSit,
            CancelAutoMove: cancelAutoMove,
            ClearTooltip: clearTooltip);
    }

    public static LegacyActorRuntimeReferenceClearDecision ResolveSameIdRespawn(
        int respawnedRecogId,
        bool createdNewActiveActor,
        int selectedRecogId,
        int autoHitTargetRecogId,
        int autoPlayTargetRecogId,
        int autoDigSitTargetRecogId,
        bool tooltipVisible)
    {
        if (!createdNewActiveActor)
            return default;

        return Resolve(
            respawnedRecogId,
            selectedRecogId,
            autoHitTargetRecogId,
            autoPlayTargetRecogId,
            autoDigSitTargetRecogId,
            tooltipVisible);
    }
}
