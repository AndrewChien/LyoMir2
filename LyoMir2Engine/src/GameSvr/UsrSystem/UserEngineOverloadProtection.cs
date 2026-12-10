using AdminContracts;

namespace GameSvr;

public partial class UserEngine
{
    private readonly GameOverloadProtection _overloadProtection;

    internal GameServerOverloadSnapshotDto GetOverloadProtectionSnapshot() =>
        _overloadProtection.GetSnapshot();

    private void ApplyPendingOverloadProtection(long worldTick)
    {
        if (!_overloadProtection.TryApplyPending(worldTick, ApplyOverloadProfile, out var snapshot))
        {
            return;
        }

        M2Share.MainOutMessage(
            "[OVERLOAD-STATE-APPLIED] version=" + snapshot.AppliedVersion
            + " worldTick=" + snapshot.AppliedAtWorldTick
            + " level=" + snapshot.AppliedState
            + " ai=" + snapshot.AppliedActions.NonCriticalAiDecisionsPerTick
            + " broadcastBytes=" + snapshot.AppliedActions.BroadcastMaxBatchBytes
            + " broadcastMessages=" + snapshot.AppliedActions.BroadcastMaxBatchMessages
            + " monsterSpawns=" + snapshot.AppliedActions.MaxMonsterSpawnsPerTick
            + " robotLogin=" + snapshot.AppliedActions.AllowRobotLogin
            + " humanLoginRate=" + snapshot.AppliedActions.HumanLoginRatePerSecond
            + " rejectNewLogins=" + snapshot.AppliedActions.RejectNewHumanLogins
            + " reason=" + snapshot.Reason);
    }

    private GameServerRuntimeTuningValuesDto ApplyOverloadProfile(GameOverloadRuntimeProfile profile)
    {
        _overloadRuntimeProfile = profile;
        return ApplyEffectiveRuntimeTuningValues();
    }

    internal void ApplyPendingOverloadProtectionForValidation(long worldTick) =>
        ApplyPendingOverloadProtection(worldTick);
}
