using System.Runtime.CompilerServices;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterEcsWorldTests
{
    [Fact]
    public void HotComponentsContainNoManagedReferences()
    {
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<MonsterIdentityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TransformComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<MovementComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<HealthComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<CombatComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TargetComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<MonsterAiStateComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<CooldownComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<SpawnLinkComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<MonsterStatusComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<SummonLinkComponent>());

        Assert.True(Unsafe.SizeOf<MonsterIdentityComponent>() <= 16);
        Assert.True(Unsafe.SizeOf<TransformComponent>() <= 16);
        Assert.True(Unsafe.SizeOf<HealthComponent>() <= 8);
        Assert.True(Unsafe.SizeOf<CooldownComponent>() <= 12);
        Assert.True(Unsafe.SizeOf<SummonLinkComponent>() <= 20);
    }

    [Fact]
    public void SummonLinkParticipatesInSnapshotAndFullStateHash()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 2, structuralCapacity: 2);
        MonsterSpawn spawn = CreateSpawn(1001) with
        {
            Summon = new SummonLinkComponent
            {
                MasterExternalObjectId = 77,
                RoyaltyTick = 5_000,
                MasterTick = 200,
                KillCount = 9,
                ExperienceLevel = 3,
                MakeLevel = 2,
                AttackMode = 1,
                Flags = SummonLinkComponent.NoLevelUpMask
            }
        };
        Assert.True(world.StructuralChanges.TrySpawn(spawn));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.True(world.TryGetEntity(1001, out EntityId entity));
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot snapshot));
        Assert.Equal(spawn.Summon, snapshot.Summon);
        ulong before = world.ComputeStateHash();

        SummonLinkComponent changedSummon = snapshot.Summon;
        changedSummon.ExperienceLevel = 4;
        var update = new MonsterStateUpdate(
            snapshot.Transform, snapshot.Movement, snapshot.Health, snapshot.Combat, snapshot.Target,
            snapshot.AiState, snapshot.Cooldown, snapshot.Status,
            changedSummon);
        Assert.True(world.TrySynchronize(entity, update));
        Assert.NotEqual(before, world.ComputeStateHash());
    }

    [Fact]
    public void StructuralChangesAreBoundedAndAppliedAtPhaseBoundary()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 1, structuralCapacity: 1);
        MonsterSpawn spawn = CreateSpawn(1001);

        Assert.True(world.StructuralChanges.TrySpawn(spawn));
        Assert.False(world.StructuralChanges.TrySpawn(CreateSpawn(1002)));
        Assert.Equal(0, world.AliveCount);
        Assert.False(world.TryGetEntity(1001, out _));

        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.Equal(1, world.AliveCount);
        Assert.True(world.TryGetEntity(1001, out EntityId entity));
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot snapshot));
        Assert.Equal(1001, snapshot.Identity.ExternalObjectId);
        Assert.Equal(1, world.StructuralChanges.RejectedCount);
    }

    [Fact]
    public void EntityCapacityRejectsOverflowAtPlaybackBoundary()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 1, structuralCapacity: 2);
        Assert.True(world.StructuralChanges.TrySpawn(CreateSpawn(1001)));
        Assert.True(world.StructuralChanges.TrySpawn(CreateSpawn(1002)));

        Assert.Equal(new StructuralPlaybackResult(1, 1), world.ApplyStructuralChanges());
        Assert.Equal(1, world.AliveCount);
        Assert.True(world.TryGetEntity(1001, out _));
        Assert.False(world.TryGetEntity(1002, out _));
    }

    [Fact]
    public void CachedSystemAndStableHashAreDeterministic()
    {
        using var first = new DefaultEcsMonsterWorld();
        using var second = new DefaultEcsMonsterWorld();
        for (var id = 1; id <= 32; id++)
        {
            Assert.True(first.StructuralChanges.TrySpawn(CreateSpawn(id)));
            Assert.True(second.StructuralChanges.TrySpawn(CreateSpawn(id)));
        }

        first.ApplyStructuralChanges();
        second.ApplyStructuralChanges();
        first.AdvanceCooldowns(125);
        second.AdvanceCooldowns(125);

        Assert.Equal(first.ComputeStateHash(), second.ComputeStateHash());
    }

    [Fact]
    public void DestroyPlaybackInvalidatesHandleBeforeSlotReuse()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 1);
        world.StructuralChanges.TrySpawn(CreateSpawn(7));
        world.ApplyStructuralChanges();
        Assert.True(world.TryGetEntity(7, out EntityId oldHandle));

        world.StructuralChanges.TryDestroy(oldHandle);
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.False(world.TryGetSnapshot(oldHandle, out _));

        world.StructuralChanges.TrySpawn(CreateSpawn(8));
        world.ApplyStructuralChanges();
        Assert.True(world.TryGetEntity(8, out EntityId replacement));
        Assert.Equal(oldHandle.Index, replacement.Index);
        Assert.NotEqual(oldHandle.Generation, replacement.Generation);
    }

    private static MonsterSpawn CreateSpawn(int externalObjectId) => new(
        externalObjectId,
        TemplateId: 10,
        new TransformComponent { MapId = 1, X = externalObjectId, Y = 20, Direction = 3 },
        new MovementComponent { DestinationX = 30, DestinationY = 40, Speed = 100, NextMoveTick = 5 },
        new HealthComponent { Current = 500, Maximum = 500 },
        new CombatComponent { Attack = 30, Defense = 20, MagicDefense = 15, Accuracy = 10, Agility = 8 },
        new TargetComponent { Target = EntityId.Invalid },
        new MonsterAiStateComponent { NextThinkTick = 10, ThinkInterval = 100, Flags = 1, RandomState = 42 },
        new CooldownComponent { AttackRemainingMilliseconds = 500, SkillRemainingMilliseconds = 750 },
        new SpawnLinkComponent { SpawnDefinitionId = 2, HomeX = 10, HomeY = 20, HomeRange = 12 },
        new MonsterStatusComponent { Flags = 4 });
}
