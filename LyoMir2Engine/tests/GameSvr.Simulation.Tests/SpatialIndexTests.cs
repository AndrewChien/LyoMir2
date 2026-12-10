using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class SpatialIndexTests
{
    [Fact]
    public void QueryFiltersMapLayerFactionRadiusAndExcludedEntity()
    {
        var index = new UniformGridSpatialIndex(8, cellSize: 4);
        var monster = new EntityId(0, 1);
        var friendly = new EntityId(1, 1);
        var player = new EntityId(2, 1);
        var otherMap = new EntityId(3, 1);
        var outsideCircle = new EntityId(4, 1);

        Assert.True(index.TryAdd(new SpatialEntry(monster, 100, 1, 10, 10, SpatialLayer.Monster, 0b01)));
        Assert.True(index.TryAdd(new SpatialEntry(friendly, 101, 1, 12, 10, SpatialLayer.Monster, 0b10)));
        Assert.True(index.TryAdd(new SpatialEntry(player, 102, 1, 10, 13, SpatialLayer.Player, 0b01)));
        Assert.True(index.TryAdd(new SpatialEntry(otherMap, 103, 2, 10, 10, SpatialLayer.Monster, 0b01)));
        Assert.True(index.TryAdd(new SpatialEntry(outsideCircle, 104, 1, 13, 13, SpatialLayer.Monster, 0b01)));

        Span<SpatialEntry> hits = stackalloc SpatialEntry[4];
        var query = new SpatialQuery(
            MapId: 1,
            CenterX: 10,
            CenterY: 10,
            Radius: 3,
            Layers: SpatialLayer.Monster,
            ExcludedEntity: monster,
            ExcludedFactionMask: 0b10);
        SpatialQueryResult result = index.Query(query, hits);

        Assert.Equal(0, result.MatchedCount);
        Assert.Equal(0, result.WrittenCount);

        query = query with { ExcludedFactionMask = 0, ExcludedEntity = EntityId.Invalid };
        result = index.Query(query, hits);
        Assert.Equal(2, result.MatchedCount);
        Assert.Contains(hits[..result.WrittenCount].ToArray(), entry => entry.Entity == monster);
        Assert.Contains(hits[..result.WrittenCount].ToArray(), entry => entry.Entity == friendly);
    }

    [Fact]
    public void MoveRemoveAndGenerationChecksKeepBucketsConsistent()
    {
        var index = new UniformGridSpatialIndex(2, cellSize: 8);
        var firstGeneration = new EntityId(12, 1);
        Assert.True(index.TryAdd(new SpatialEntry(firstGeneration, 500, 7, -1, -9, SpatialLayer.Monster)));
        Assert.True(index.TryUpdate(firstGeneration, 7, 17, 25, SpatialLayer.Monster));

        Span<SpatialEntry> hits = stackalloc SpatialEntry[2];
        Assert.Equal(0, index.Query(new SpatialQuery(7, -1, -9, 1, SpatialLayer.Monster), hits).MatchedCount);
        Assert.Equal(1, index.Query(new SpatialQuery(7, 17, 25, 0, SpatialLayer.Monster), hits).MatchedCount);
        Assert.False(index.TryGet(new EntityId(12, 2), out _));
        Assert.False(index.TryRemove(new EntityId(12, 2)));
        Assert.True(index.TryRemove(firstGeneration));

        var secondGeneration = new EntityId(12, 2);
        Assert.True(index.TryAdd(new SpatialEntry(secondGeneration, 501, 7, -8, -8, SpatialLayer.Monster)));
        Assert.False(index.TryGet(firstGeneration, out _));
        Assert.True(index.TryGet(secondGeneration, out SpatialEntry replacement));
        Assert.Equal(501, replacement.ExternalObjectId);
    }

    [Fact]
    public void BoundedDestinationReportsTruncationWithoutAllocatingDuringSteadyStateQueries()
    {
        var index = new UniformGridSpatialIndex(64, cellSize: 8);
        for (int i = 0; i < 32; i++)
        {
            Assert.True(index.TryAdd(new SpatialEntry(new EntityId(i, 1), 1_000 + i, 1, i % 8, i / 8, SpatialLayer.Monster)));
        }

        Span<SpatialEntry> hits = stackalloc SpatialEntry[5];
        var query = new SpatialQuery(1, 3, 2, 16, SpatialLayer.Monster);
        SpatialQueryResult result = index.Query(query, hits);
        Assert.Equal(32, result.MatchedCount);
        Assert.Equal(5, result.WrittenCount);
        Assert.True(result.Truncated);

        index.Query(query, hits);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            index.Query(query, hits);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void MonsterWorldMaintainsSpatialIndexAcrossStructuralAndStateChanges()
    {
        using var world = new DefaultEcsMonsterWorld(8, 8);
        Assert.True(world.StructuralChanges.TrySpawn(Spawn(900, 1, 3, 4, 5)));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.True(world.TryGetEntity(900, out EntityId entity));

        Span<SpatialEntry> hits = stackalloc SpatialEntry[2];
        Assert.Equal(1, world.SpatialIndex.Query(new SpatialQuery(3, 4, 5, 0, SpatialLayer.Monster), hits).MatchedCount);

        MonsterStateUpdate update = Update(3, 20, 21);
        Assert.True(world.TrySynchronize(entity, update));
        Assert.Equal(0, world.SpatialIndex.Query(new SpatialQuery(3, 4, 5, 0, SpatialLayer.Monster), hits).MatchedCount);
        Assert.Equal(1, world.SpatialIndex.Query(new SpatialQuery(3, 20, 21, 0, SpatialLayer.Monster), hits).MatchedCount);

        Assert.True(world.StructuralChanges.TryDestroy(entity));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.Equal(0, world.SpatialIndex.Count);
    }

    private static MonsterSpawn Spawn(int externalId, int templateId, int mapId, int x, int y) => new(
        externalId,
        templateId,
        new TransformComponent { MapId = mapId, X = x, Y = y },
        default,
        new HealthComponent { Current = 10, Maximum = 10 },
        default,
        default,
        default,
        default,
        default,
        default);

    private static MonsterStateUpdate Update(int mapId, int x, int y) => new(
        new TransformComponent { MapId = mapId, X = x, Y = y },
        default,
        new HealthComponent { Current = 10, Maximum = 10 },
        default,
        default,
        default,
        default,
        default);
}
