using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class AutoPlayDeathRules
{
    public const int LegacyWaitBeforeExitMs = 2000;

    public static bool IsMyselfDeadForAutoStop(ActorMarker self)
    {
        if (self.Action == Grobal2.SM_ALIVE)
            return false;

        return self.IsDead ||
               MiniMapActorMarkerRules.IsDeathAction(self.Action) ||
               (self.MaxHp > 0 && self.Hp <= 0);
    }

    public static AutoPlayDeathDecision Evaluate(bool openAutoPlay, bool timerAutoPlayEnabled, bool myselfDead)
    {
        if (!myselfDead)
            return AutoPlayDeathDecision.Continue;

        bool legacyTimerBranch = openAutoPlay && timerAutoPlayEnabled;
        return new AutoPlayDeathDecision(
            ShouldStopTimerAutoPlay: legacyTimerBranch,
            ClearAutoPlayTarget: legacyTimerBranch,
            ClearAutoPickupItem: legacyTimerBranch,
            ResetAutoPlayStatus: legacyTimerBranch,
            ClearMoveTarget: legacyTimerBranch,
            CancelAutoMove: true,
            ClearAutoHitTarget: true,
            ClearAutoDigOrButch: true,
            ClearPendingPickup: true,
            SkipAutoCommandTicks: true,
            legacyTimerBranch ? LegacyWaitBeforeExitMs : 0,
            LegacyTerminatesApplication: legacyTimerBranch);
    }
}

public readonly record struct AutoPlayDeathDecision(
    bool ShouldStopTimerAutoPlay,
    bool ClearAutoPlayTarget,
    bool ClearAutoPickupItem,
    bool ResetAutoPlayStatus,
    bool ClearMoveTarget,
    bool CancelAutoMove,
    bool ClearAutoHitTarget,
    bool ClearAutoDigOrButch,
    bool ClearPendingPickup,
    bool SkipAutoCommandTicks,
    int LegacyWaitBeforeExitMs,
    bool LegacyTerminatesApplication)
{
    public static AutoPlayDeathDecision Continue => new(
        ShouldStopTimerAutoPlay: false,
        ClearAutoPlayTarget: false,
        ClearAutoPickupItem: false,
        ResetAutoPlayStatus: false,
        ClearMoveTarget: false,
        CancelAutoMove: false,
        ClearAutoHitTarget: false,
        ClearAutoDigOrButch: false,
        ClearPendingPickup: false,
        SkipAutoCommandTicks: false,
        LegacyWaitBeforeExitMs: 0,
        LegacyTerminatesApplication: false);
}
