using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class HighVolumeEntityWorldTests
{
    [Fact]
    public void RolloutOptionsDefaultOffAndAcceptShadowAndAuthorityModes()
    {
        var values = new Dictionary<string, string?>();
        HighVolumeEcsRolloutOptions defaults = HighVolumeEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault);
        Assert.Equal(MonsterEcsRolloutMode.Disabled, defaults.Mode);
        Assert.Equal(200_000, defaults.MaxEntities);
        Assert.Equal(262_144, defaults.StructuralCapacity);
        Assert.Equal(65_536, defaults.MutationCapacity);
        Assert.Equal(65_536, defaults.MaxMutationsPerTick);

        values[HighVolumeEcsRolloutOptions.ModeEnvironmentVariable] = "shadow";
        Assert.Equal(MonsterEcsRolloutMode.Shadow,
            HighVolumeEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault).Mode);
        values[HighVolumeEcsRolloutOptions.ModeEnvironmentVariable] = "authority";
        Assert.Equal(MonsterEcsRolloutMode.Authority,
            HighVolumeEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault).Mode);
        values[HighVolumeEcsRolloutOptions.ModeEnvironmentVariable] = "invalid";
        Assert.Equal(MonsterEcsRolloutMode.Disabled,
            HighVolumeEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault).Mode);
    }

    [Fact]
    public void UpsertProjectsGroundItemsAndMagicEffectsIntoLayeredSpatialIndex()
    {
        using var world = new DefaultEcsHighVolumeEntityWorld(16, 16);
        HighVolumeEntityProjection item = GroundItem(101, 7, 12, 13, 5);
        HighVolumeEntityProjection effect = MagicEffect(101, 7, 14, 13, 9);

        Assert.True(world.StructuralChanges.TryUpsert(item));
        Assert.True(world.StructuralChanges.TryUpsert(effect));
        Assert.Equal(new StructuralPlaybackResult(2, 0), world.ApplyStructuralChanges());
        Assert.Equal(2, world.AliveCount);

        Span<SpatialEntry> entries = stackalloc SpatialEntry[4];
        SpatialQueryResult itemQuery = world.SpatialIndex.Query(
            new SpatialQuery(7, 12, 13, 4, SpatialLayer.GroundItem), entries);
        Assert.Equal(1, itemQuery.WrittenCount);
        Assert.Equal(101, entries[0].ExternalObjectId);
        Assert.Equal(SpatialLayer.GroundItem, entries[0].Layer);

        SpatialQueryResult effectQuery = world.SpatialIndex.Query(
            new SpatialQuery(7, 14, 13, 4, SpatialLayer.MagicEffect), entries);
        Assert.Equal(1, effectQuery.WrittenCount);
        Assert.Equal(SpatialLayer.MagicEffect, entries[0].Layer);
    }

    [Fact]
    public void UpsertMovesAndUpdatesExistingEntityWithoutChangingGeneration()
    {
        using var world = new DefaultEcsHighVolumeEntityWorld(4, 8);
        HighVolumeEntityProjection initial = GroundItem(7, 1, 2, 3, 1);
        Assert.True(world.StructuralChanges.TryUpsert(initial));
        world.ApplyStructuralChanges();
        Assert.True(world.TryGetEntity(initial.Key, out EntityId entity));

        HighVolumeEntityProjection updated = GroundItem(7, 2, 20, 30, 99);
        Assert.True(world.StructuralChanges.TryUpsert(updated));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.True(world.TryGetEntity(initial.Key, out EntityId sameEntity));
        Assert.Equal(entity, sameEntity);
        Assert.True(world.TryGetSnapshot(entity, out HighVolumeEntitySnapshot snapshot));
        Assert.Equal(2, snapshot.Transform.MapId);
        Assert.Equal(20, snapshot.Transform.X);
        Assert.Equal(99, snapshot.GroundItem.Count);
        Assert.True(world.SpatialIndex.TryGet(entity, out SpatialEntry spatial));
        Assert.Equal((2, 20, 30), (spatial.MapId, spatial.X, spatial.Y));
    }

    [Fact]
    public void DestroyRejectsStaleKeyAndRegistryReusesIndexWithNewGeneration()
    {
        using var world = new DefaultEcsHighVolumeEntityWorld(2, 8);
        HighVolumeEntityProjection first = GroundItem(1, 1, 1, 1, 1);
        world.StructuralChanges.TryUpsert(first);
        world.ApplyStructuralChanges();
        Assert.True(world.TryGetEntity(first.Key, out EntityId firstEntity));

        world.StructuralChanges.TryDestroy(first.Key);
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.False(world.TryGetSnapshot(firstEntity, out _));

        HighVolumeEntityProjection second = GroundItem(2, 1, 2, 2, 1);
        world.StructuralChanges.TryUpsert(second);
        world.ApplyStructuralChanges();
        Assert.True(world.TryGetEntity(second.Key, out EntityId secondEntity));
        Assert.Equal(firstEntity.Index, secondEntity.Index);
        Assert.NotEqual(firstEntity.Generation, secondEntity.Generation);
    }

    [Fact]
    public void ShadowRunnerProducesMatchingHashAndReportsCapacityRejection()
    {
        using var runner = new HighVolumeEntityShadowRunner(
            new DefaultEcsHighVolumeEntityWorld(2, 4),
            maxEntities: 1);
        HighVolumeEntityProjection item = GroundItem(1, 1, 10, 10, 3);
        Assert.True(runner.TryUpsert(item));
        HighVolumeEcsShadowTickResult first = runner.CompleteTick();
        Assert.True(first.Matched);
        Assert.Equal(first.LegacyHash, first.EcsHash);
        Assert.Equal(1, first.Alive);
        Assert.True(runner.TryGetSnapshot(item.Key, out HighVolumeEntitySnapshot snapshot));
        Assert.Equal(3, snapshot.GroundItem.Count);

        Assert.False(runner.TryUpsert(MagicEffect(2, 1, 10, 10, 8)));
        HighVolumeEcsShadowTickResult rejected = runner.CompleteTick();
        Assert.False(rejected.Matched);
        Assert.Equal(1, rejected.Rejected);
        Assert.Equal(1, rejected.Alive);

        Assert.True(runner.TryDestroy(item.Key));
        HighVolumeEcsShadowTickResult removed = runner.CompleteTick();
        Assert.True(removed.Matched);
        Assert.Equal(1, removed.Destroyed);
        Assert.Equal(0, removed.Alive);
    }

    [Fact]
    public void UnchangedShadowHashChecksDoNotAllocateAfterWarmup()
    {
        using var runner = new HighVolumeEntityShadowRunner(
            new DefaultEcsHighVolumeEntityWorld(128, 128),
            maxEntities: 128);
        for (var index = 1; index <= 100; index++)
        {
            Assert.True(runner.TryUpsert(GroundItem(index, 1, index % 20, index / 20, index)));
        }
        Assert.True(runner.CompleteTick().Matched);
        for (var index = 0; index < 10; index++) Assert.True(runner.CompleteTick().Matched);

        var allMatched = true;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 100; index++) allMatched &= runner.CompleteTick().Matched;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allMatched);
        Assert.Equal(0, allocated);
    }
    [Fact]
    public void StructuralCommandBufferIsBounded()
    {
        var buffer = new HighVolumeEntityCommandBuffer(1);
        Assert.True(buffer.TryUpsert(GroundItem(1, 1, 0, 0, 1)));
        Assert.False(buffer.TryDestroy(new HighVolumeEntityKey(HighVolumeEntityKind.GroundItem, 1)));
        Assert.Equal(1, buffer.Count);
        Assert.Equal(1, buffer.RejectedCount);
    }

    private static HighVolumeEntityProjection GroundItem(int id, int mapId, int x, int y, int count) => new(
        new HighVolumeEntityKey(HighVolumeEntityKind.GroundItem, id),
        new TransformComponent { MapId = mapId, X = x, Y = y },
        new GroundItemComponent { Looks = 10, Count = count, CanPickUpTick = 100 },
        default);

    private static HighVolumeEntityProjection MagicEffect(int id, int mapId, int x, int y, int damage) => new(
        new HighVolumeEntityKey(HighVolumeEntityKind.MagicEffect, id),
        new TransformComponent { MapId = mapId, X = x, Y = y },
        default,
        new MagicEffectComponent { EventType = 4, Damage = damage, ContinueTime = 5000, Flags = 3 });
}
