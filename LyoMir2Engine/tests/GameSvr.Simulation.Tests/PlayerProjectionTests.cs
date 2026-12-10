using System.Runtime.CompilerServices;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class PlayerProjectionTests
{
    [Fact]
    public void PlayerHotComponentsContainNoManagedReferences()
    {
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerIdentityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TransformComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerVisibilityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerMovementComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerVitalsComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerCombatHotComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerRuntimeFlagsComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerProjectionHandle>());

        Assert.True(Unsafe.SizeOf<PlayerIdentityComponent>() <= 16);
        Assert.True(Unsafe.SizeOf<PlayerVisibilityComponent>() <= 20);
        Assert.True(Unsafe.SizeOf<PlayerVitalsComponent>() <= 16);
        Assert.True(Unsafe.SizeOf<PlayerCombatHotComponent>() <= 48);
    }

    [Fact]
    public void UpsertProjectsOnlyHotStateAndPreservesGenerationSafety()
    {
        using var world = new DefaultEcsPlayerProjectionWorld(maxEntities: 1);
        PlayerProjectionUpdate first = CreateUpdate(1001, x: 10, health: 500);

        Assert.True(world.TryUpsert(first, out EntityId firstEntity));
        Assert.True(world.TryGetSnapshot(firstEntity, out PlayerProjectionSnapshot snapshot));
        Assert.Equal(10, snapshot.Transform.X);
        Assert.Equal(500, snapshot.Vitals.Health);
        Assert.Equal(7, snapshot.Visibility.VisibleActors);
        Assert.Equal(1002, snapshot.Combat.TargetExternalObjectId);

        PlayerProjectionUpdate changed = CreateUpdate(1001, x: 12, health: 450);
        Assert.True(world.TryUpsert(changed, out EntityId sameEntity));
        Assert.Equal(firstEntity, sameEntity);
        Assert.True(world.TryGetSnapshot(sameEntity, out snapshot));
        Assert.Equal(12, snapshot.Transform.X);
        Assert.Equal(450, snapshot.Vitals.Health);

        Assert.True(world.TryRemove(1001));
        Assert.False(world.TryGetSnapshot(firstEntity, out _));
        Assert.True(world.TryUpsert(CreateUpdate(2001, x: 20, health: 600), out EntityId replacement));
        Assert.Equal(firstEntity.Index, replacement.Index);
        Assert.NotEqual(firstEntity.Generation, replacement.Generation);
    }

    [Fact]
    public void CapacityAndExternalIdentityAreBounded()
    {
        using var world = new DefaultEcsPlayerProjectionWorld(maxEntities: 1);
        Assert.False(world.TryUpsert(CreateUpdate(0, 1, 1), out _));
        Assert.True(world.TryUpsert(CreateUpdate(1, 1, 1), out _));
        Assert.False(world.TryUpsert(CreateUpdate(2, 2, 2), out _));
        Assert.Equal(1, world.AliveCount);
    }

    [Fact]
    public void StateHashChangesWithProjectedHotState()
    {
        using var world = new DefaultEcsPlayerProjectionWorld();
        Assert.True(world.TryUpsert(CreateUpdate(7, 3, 100), out _));
        ulong before = world.ComputeStateHash();
        Assert.True(world.TryUpsert(CreateUpdate(7, 4, 99), out _));
        Assert.NotEqual(before, world.ComputeStateHash());
    }

    [Fact]
    public void StableHandleRejectsRemovedReusedAndForeignWorldEntities()
    {
        using var world = new DefaultEcsPlayerProjectionWorld(maxEntities: 1);
        Assert.True(world.TryUpsert(CreateUpdate(7, 3, 100), out EntityId firstEntity));
        Assert.True(world.TryGetHandle(7, out PlayerProjectionHandle firstHandle));
        Assert.True(firstHandle.IsValid);
        Assert.Equal(world.WorldInstanceId, firstHandle.WorldInstanceId);
        Assert.Equal(firstEntity, firstHandle.Entity);
        Assert.True(world.TryGetSnapshot(firstHandle, out PlayerProjectionSnapshot firstSnapshot));
        Assert.Equal(7, firstSnapshot.Identity.ExternalObjectId);
        Assert.False(world.TryGetSnapshot(firstHandle with { ExternalObjectId = 8 }, out _));
        Assert.False(world.TryGetSnapshot(firstHandle with { WorldInstanceId = firstHandle.WorldInstanceId + 1 }, out _));

        Assert.True(world.TryUpsert(CreateUpdate(7, 4, 99), out EntityId sameEntity));
        Assert.Equal(firstEntity, sameEntity);
        Assert.True(world.TryGetSnapshot(firstHandle, out PlayerProjectionSnapshot refreshed));
        Assert.Equal(4, refreshed.Transform.X);

        Assert.True(world.TryRemove(7));
        Assert.False(world.TryGetSnapshot(firstHandle, out _));
        Assert.True(world.TryUpsert(CreateUpdate(8, 8, 88), out EntityId replacement));
        Assert.Equal(firstEntity.Index, replacement.Index);
        Assert.NotEqual(firstEntity.Generation, replacement.Generation);
        Assert.False(world.TryGetSnapshot(firstHandle, out _));

        using var otherWorld = new DefaultEcsPlayerProjectionWorld(maxEntities: 1);
        Assert.True(otherWorld.TryUpsert(CreateUpdate(7, 7, 77), out _));
        Assert.NotEqual(world.WorldInstanceId, otherWorld.WorldInstanceId);
        Assert.False(otherWorld.TryGetSnapshot(firstHandle, out _));
    }

    private static PlayerProjectionUpdate CreateUpdate(int objectId, int x, int health) => new(
        objectId,
        new TransformComponent { MapId = 1, X = x, Y = 20, Direction = 3 },
        new PlayerVisibilityComponent
        {
            ViewRange = 12,
            VisibleActors = 7,
            VisibleItems = 2,
            VisibleEvents = 1,
            IsVisibilityActive = 1
        },
        new PlayerMovementComponent
        {
            DestinationX = 30,
            DestinationY = 31,
            WalkSpeed = 600,
            WalkStep = 2,
            WalkCount = 3,
            LastWalkTick = 1000
        },
        new PlayerVitalsComponent { Health = health, MaxHealth = 800, Mana = 200, MaxMana = 300 },
        new PlayerCombatHotComponent
        {
            Attack = 0x00280010,
            Magic = 0x00140008,
            Taoism = 0x00100006,
            Defense = 0x00120009,
            MagicDefense = 0x00110008,
            TargetExternalObjectId = 1002,
            LastAttackTick = 900,
            NextAttackDelay = 700,
            AttackSpeed = 4,
            Accuracy = 12,
            Agility = 15
        },
        new PlayerRuntimeFlagsComponent());
}
