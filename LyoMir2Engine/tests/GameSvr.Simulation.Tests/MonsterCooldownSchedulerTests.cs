using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterCooldownSchedulerTests
{
    [Fact]
    public void AuthorityUsesBucketsAndNeverRunsLegacyEntityScan()
    {
        using var world = World(MonsterCooldownSchedulerMode.Authority, maxEntities: 4);
        Spawn(world, 1, attack: 500, skill: 750);
        Assert.True(world.TryGetEntity(1, out EntityId entity));
        Assert.Equal(2, world.CooldownSchedulerMetrics.Scheduled);

        world.AdvanceCooldowns(125);
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot first));
        Assert.Equal(375, first.Cooldown.AttackRemainingMilliseconds);
        Assert.Equal(625, first.Cooldown.SkillRemainingMilliseconds);
        Assert.Equal(0, world.CooldownSchedulerMetrics.LegacyEntitiesScanned);

        world.AdvanceCooldowns(375);
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot second));
        Assert.Equal(0, second.Cooldown.AttackRemainingMilliseconds);
        Assert.Equal(250, second.Cooldown.SkillRemainingMilliseconds);
        Assert.Equal(0, second.Cooldown.ReadyFlags & CooldownComponent.AttackReadyMask);
        Assert.Equal(0, world.CooldownSchedulerMetrics.Expired);

        world.AdvanceCooldowns(1);
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot expired));
        Assert.Equal(CooldownComponent.AttackReadyMask, expired.Cooldown.ReadyFlags & CooldownComponent.AttackReadyMask);
        Assert.Equal(1, world.CooldownSchedulerMetrics.Expired);
        Assert.True(world.CooldownSchedulerMetrics.BucketsVisited > 0);
    }

    [Fact]
    public void SynchronizationOnlyReschedulesWhenAbsoluteDueChanges()
    {
        using var world = World(MonsterCooldownSchedulerMode.Authority, maxEntities: 2);
        Spawn(world, 2, attack: 500, skill: 0);
        Assert.True(world.TryGetEntity(2, out EntityId entity));
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot snapshot));
        MonsterStateUpdate unchanged = Update(snapshot, attack: 500, skill: 0);
        Assert.True(world.TrySynchronize(entity, unchanged));
        Assert.Equal(0, world.CooldownSchedulerMetrics.Rescheduled);

        MonsterStateUpdate changed = Update(snapshot, attack: 800, skill: 300);
        Assert.True(world.TrySynchronize(entity, changed));
        Assert.Equal(1, world.CooldownSchedulerMetrics.Rescheduled);
        Assert.Equal(2, world.CooldownSchedulerMetrics.Scheduled);
        world.AdvanceCooldowns(300);
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot advanced));
        Assert.Equal(500, advanced.Cooldown.AttackRemainingMilliseconds);
        Assert.Equal(0, advanced.Cooldown.SkillRemainingMilliseconds);
        Assert.Equal(0, advanced.Cooldown.ReadyFlags & CooldownComponent.SkillReadyMask);
    }

    [Fact]
    public void ShadowComparesWheelAgainstLegacyWhileDisabledRetainsRollbackPath()
    {
        using var shadow = World(MonsterCooldownSchedulerMode.Shadow, maxEntities: 2);
        Spawn(shadow, 3, attack: 400, skill: 600);
        Assert.True(shadow.TryGetEntity(3, out EntityId shadowEntity));
        shadow.AdvanceCooldowns(125);
        Assert.Equal(1, shadow.CooldownSchedulerMetrics.LegacyEntitiesScanned);
        Assert.Equal(0, shadow.CooldownSchedulerMetrics.ShadowDivergences);

        shadow.AdvanceCooldowns(275);
        Assert.True(shadow.TryGetSnapshot(shadowEntity, out MonsterSnapshot exactBoundary));
        Assert.Equal(0, exactBoundary.Cooldown.AttackRemainingMilliseconds);
        Assert.Equal(0, exactBoundary.Cooldown.ReadyFlags & CooldownComponent.AttackReadyMask);
        shadow.AdvanceCooldowns(1);
        Assert.True(shadow.TryGetSnapshot(shadowEntity, out MonsterSnapshot ready));
        Assert.Equal(CooldownComponent.AttackReadyMask, ready.Cooldown.ReadyFlags & CooldownComponent.AttackReadyMask);
        Assert.Equal(0, shadow.CooldownSchedulerMetrics.ShadowDivergences);

        using var disabled = World(MonsterCooldownSchedulerMode.Disabled, maxEntities: 2);
        Spawn(disabled, 4, attack: 400, skill: 600);
        disabled.AdvanceCooldowns(125);
        Assert.Equal(MonsterCooldownSchedulerMode.Disabled, disabled.EffectiveCooldownSchedulerMode);
        Assert.Equal(1, disabled.CooldownSchedulerMetrics.LegacyEntitiesScanned);
    }

    [Fact]
    public void DestroyCancelsTimersAndAuthoritySteadyStateIsAllocationFree()
    {
        using var world = World(MonsterCooldownSchedulerMode.Authority, maxEntities: 64);
        for (var id = 1; id <= 64; id++) Spawn(world, id, attack: 1_000_000, skill: 900_000);
        Assert.True(world.TryGetEntity(1, out EntityId first));
        world.StructuralChanges.TryDestroy(first);
        world.ApplyStructuralChanges();
        Assert.Equal(2, world.CooldownSchedulerMetrics.Cancelled);

        world.AdvanceCooldowns(20);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 2; tick <= 1001; tick++) world.AdvanceCooldowns(20);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(0, world.CooldownSchedulerMetrics.LegacyEntitiesScanned);
        Assert.Equal(MonsterCooldownSchedulerMode.Authority, world.EffectiveCooldownSchedulerMode);
    }

    private static DefaultEcsMonsterWorld World(MonsterCooldownSchedulerMode mode, int maxEntities) => new(
        maxEntities,
        structuralCapacity: Math.Max(128, maxEntities),
        templates: null,
        cooldownScheduler: new MonsterCooldownSchedulerRollout(mode, BucketCount: 64, ResolutionMilliseconds: 20));

    private static void Spawn(DefaultEcsMonsterWorld world, int id, int attack, int skill)
    {
        Assert.True(world.StructuralChanges.TrySpawn(new MonsterSpawn(
            id,
            TemplateId: 1,
            new TransformComponent { MapId = 1, X = id, Y = 1 },
            new MovementComponent(),
            new HealthComponent { Current = 1, Maximum = 1 },
            new CombatComponent(),
            new TargetComponent(),
            new MonsterAiStateComponent(),
            Cooldown(attack, skill),
            new SpawnLinkComponent(),
            new MonsterStatusComponent())));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
    }

    private static MonsterStateUpdate Update(in MonsterSnapshot snapshot, int attack, int skill) => new(
        snapshot.Transform,
        snapshot.Movement,
        snapshot.Health,
        snapshot.Combat,
        snapshot.Target,
        snapshot.AiState,
        Cooldown(attack, skill),
        snapshot.Status);

    private static CooldownComponent Cooldown(int attack, int skill) => new()
    {
        AttackRemainingMilliseconds = attack,
        SkillRemainingMilliseconds = skill,
        ReadyFlags = (byte)(
            (attack == 0 ? CooldownComponent.AttackReadyMask : 0) |
            (skill == 0 ? CooldownComponent.SkillReadyMask : 0))
    };
}
