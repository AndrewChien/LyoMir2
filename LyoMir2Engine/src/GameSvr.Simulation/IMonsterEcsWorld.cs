namespace GameSvr.Simulation;

public interface IMonsterEcsWorld : IDisposable
{
    MonsterEntityCommandBuffer StructuralChanges { get; }

    MonsterScriptCommandBuffer ScriptCommands { get; }

    int AliveCount { get; }

    ISpatialIndex SpatialIndex { get; }

    MonsterCooldownSchedulerMode EffectiveCooldownSchedulerMode { get; }

    string CooldownSchedulerFallbackReason { get; }

    MonsterCooldownSchedulerMetrics CooldownSchedulerMetrics { get; }

    bool TryGetEntity(int externalObjectId, out EntityId entity);

    bool TrySynchronize(EntityId entity, in MonsterStateUpdate update);

    bool TryGetSnapshot(EntityId entity, out MonsterSnapshot snapshot);

    bool TryGetTemplate(EntityId entity, out MonsterTemplate template);

    StructuralPlaybackResult ApplyStructuralChanges();

    MonsterScriptCommandPlaybackResult ApplyScriptCommands(int maxCommands);

    void AdvanceCooldowns(int elapsedMilliseconds);

    ulong ComputeStateHash();
}
