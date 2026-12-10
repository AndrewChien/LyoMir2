using AdminContracts;
using GameSvr.Runtime;

namespace GameSvr;

public partial class UserEngine
{
    private readonly GameRuntimeTuningCoordinator _runtimeTuningCoordinator;
    private GameRuntimeTuningValues _manualRuntimeTuningValues;
    private GameOverloadRuntimeProfile _overloadRuntimeProfile = GameOverloadRuntimeProfile.Normal;
    private int _maxMonsterSpawnsPerTick;
    private int _remainingMonsterSpawnsThisTick = int.MaxValue;

    internal GameServerRuntimeTuningSnapshotDto GetRuntimeTuningSnapshot() =>
        _runtimeTuningCoordinator.GetSnapshot();

    internal GameServerRuntimeTuningPreviewDto PreviewRuntimeTuning(
        GameServerRuntimeTuningUpdateRequestDto request) =>
        _runtimeTuningCoordinator.Preview(request);

    internal GameServerRuntimeTuningUpdateResultDto RequestRuntimeTuningUpdate(
        GameServerRuntimeTuningUpdateRequestDto request) =>
        _runtimeTuningCoordinator.RequestUpdate(request);

    private void ApplyPendingRuntimeTuning(long worldTick)
    {
        if (!_runtimeTuningCoordinator.TryApplyPending(worldTick, ApplyRuntimeTuningValues, out var snapshot))
        {
            return;
        }

        M2Share.MainOutMessage(
            "[RUNTIME-TUNING] service=GameSvr"
            + " version=" + snapshot.AppliedVersion
            + " worldTick=" + snapshot.AppliedAtWorldTick
            + " actor=" + snapshot.RequestedBy
            + " reason=" + snapshot.Reason
            + " ai=" + snapshot.Applied.NonCriticalAiDecisionsPerTick
            + " broadcastBytes=" + snapshot.Applied.BroadcastMaxBatchBytes
            + " broadcastMessages=" + snapshot.Applied.BroadcastMaxBatchMessages
            + " monsterSpawns=" + snapshot.Applied.MaxMonsterSpawnsPerTick);
    }

    private void ApplyRuntimeTuningValues(GameRuntimeTuningValues values)
    {
        _manualRuntimeTuningValues = values;
        GameServerRuntimeTuningValuesDto effective = ApplyEffectiveRuntimeTuningValues();
        _overloadProtection.RecordManualBaselineRecomputed(effective);
    }

    private GameServerRuntimeTuningValuesDto ApplyEffectiveRuntimeTuningValues()
    {
        GameServerRuntimeTuningValuesDto effective = GameOverloadProtection.ComputeEffectiveValues(
            _manualRuntimeTuningValues,
            _overloadRuntimeProfile);
        _robotDecisionBudgetScheduler.PublishMaxDecisionsPerTick(effective.NonCriticalAiDecisionsPerTick);
        _worldOutputBatcher.UpdateLimits(effective.BroadcastMaxBatchBytes, effective.BroadcastMaxBatchMessages);
        _maxMonsterSpawnsPerTick = effective.MaxMonsterSpawnsPerTick;
        _overloadProtection.UpdateAppliedEffectiveValues(effective);
        return effective;
    }

    private void ResetMonsterSpawnBudget()
    {
        _remainingMonsterSpawnsThisTick = _maxMonsterSpawnsPerTick <= 0
            ? int.MaxValue
            : _maxMonsterSpawnsPerTick;
    }

    private int LimitMonsterSpawnRequest(int requestedCount)
    {
        if (requestedCount <= 0)
        {
            return 0;
        }

        return Math.Min(requestedCount, _remainingMonsterSpawnsThisTick);
    }

    private void ConsumeMonsterSpawnBudget(int actualCount)
    {
        if (_remainingMonsterSpawnsThisTick == int.MaxValue || actualCount <= 0)
        {
            return;
        }

        _remainingMonsterSpawnsThisTick = Math.Max(0, _remainingMonsterSpawnsThisTick - actualCount);
    }

    internal void ApplyPendingRuntimeTuningForValidation(long worldTick)
    {
        ApplyPendingRuntimeTuning(worldTick);
        ResetMonsterSpawnBudget();
    }
}
