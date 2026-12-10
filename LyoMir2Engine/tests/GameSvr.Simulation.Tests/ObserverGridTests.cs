using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class ObserverGridTests
{
    [Fact]
    public void InitialRegistrationAndStableUpdatesOnlyEmitRealDeltas()
    {
        var grid = new ObserverGrid(32, 8, 16, cellSize: 4);
        EntityId observer = Id(0);
        EntityId inside = Id(1);
        EntityId corner = Id(2);
        EntityId outside = Id(3);
        Assert.True(grid.TryAddEntity(Entry(inside, 1, 10, 10)));
        Assert.True(grid.TryAddEntity(Entry(corner, 1, 13, 13)));
        Assert.True(grid.TryAddEntity(Entry(outside, 1, 14, 10)));
        Assert.True(grid.TryAddObserver(Observe(observer, 1, 10, 10, 3)));

        Span<VisibilityDelta> deltas = stackalloc VisibilityDelta[8];
        VisibilityDeltaDrainResult initial = grid.Drain(observer, deltas);
        Assert.Equal(2, initial.WrittenCount);
        Assert.All(deltas[..initial.WrittenCount].ToArray(), delta => Assert.Equal(VisibilityDeltaKind.Entered, delta.Kind));
        Assert.Contains(deltas[..initial.WrittenCount].ToArray(), delta => delta.Entry.Entity == inside);
        Assert.Contains(deltas[..initial.WrittenCount].ToArray(), delta => delta.Entry.Entity == corner);

        Assert.True(grid.TryUpdateEntity(inside, 1, 11, 10, SpatialLayer.Monster));
        Assert.True(grid.TryUpdateObserver(Observe(observer, 1, 10, 10, 3)));
        VisibilityDeltaDrainResult changed = grid.Drain(observer, deltas);
        Assert.Equal(1, changed.WrittenCount);
        Assert.Equal(VisibilityDeltaKind.Changed, deltas[0].Kind);
    }

    [Fact]
    public void EntityAndObserverMovesProduceEnteredAndLeftDeltas()
    {
        var grid = new ObserverGrid(32, 8, 16, cellSize: 4);
        EntityId observer = Id(0);
        EntityId first = Id(1);
        EntityId second = Id(2);
        Assert.True(grid.TryAddEntity(Entry(first, 1, 10, 10)));
        Assert.True(grid.TryAddEntity(Entry(second, 1, 20, 10)));
        Assert.True(grid.TryAddObserver(Observe(observer, 1, 10, 10, 2)));
        DrainAll(grid, observer);

        Assert.True(grid.TryUpdateEntity(first, 1, 13, 10, SpatialLayer.Monster));
        VisibilityDelta left = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Left, left.Kind);
        Assert.Equal(first, left.Entry.Entity);

        Assert.True(grid.TryUpdateObserver(Observe(observer, 1, 20, 10, 2)));
        VisibilityDelta entered = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Entered, entered.Kind);
        Assert.Equal(second, entered.Entry.Entity);
    }

    [Fact]
    public void MapLayerFactionDestroyAndGenerationReuseAreGenerationSafe()
    {
        var grid = new ObserverGrid(32, 8, 16);
        EntityId observer = Id(0);
        EntityId firstGeneration = new(4, 1);
        Assert.True(grid.TryAddEntity(Entry(firstGeneration, 1, 5, 5, SpatialLayer.Monster, 0b01)));
        Assert.True(grid.TryAddObserver(new ObserverRegistration(
            observer, 1, 5, 5, 3, SpatialLayer.Monster, default, 0b10)));
        Assert.Equal(firstGeneration, DrainSingle(grid, observer).Entry.Entity);

        Assert.True(grid.TryUpdateEntity(firstGeneration, 2, 5, 5, SpatialLayer.Monster, 0b01));
        Assert.Equal(VisibilityDeltaKind.Left, DrainSingle(grid, observer).Kind);
        Assert.True(grid.TryUpdateEntity(firstGeneration, 1, 5, 5, SpatialLayer.Player, 0b01));
        Assert.Empty(DrainAll(grid, observer));
        Assert.True(grid.TryUpdateEntity(firstGeneration, 1, 5, 5, SpatialLayer.Monster, 0b10));
        Assert.Empty(DrainAll(grid, observer));
        Assert.True(grid.TryUpdateEntity(firstGeneration, 1, 5, 5, SpatialLayer.Monster, 0b01));
        Assert.Equal(VisibilityDeltaKind.Entered, DrainSingle(grid, observer).Kind);
        Assert.True(grid.TryRemoveEntity(firstGeneration));
        Assert.Equal(firstGeneration, DrainSingle(grid, observer).Entry.Entity);

        EntityId secondGeneration = new(4, 2);
        Assert.True(grid.TryAddEntity(Entry(secondGeneration, 1, 5, 5, SpatialLayer.Monster, 0b01)));
        VisibilityDelta replacement = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Entered, replacement.Kind);
        Assert.Equal(secondGeneration, replacement.Entry.Entity);
        Assert.False(grid.TryGetEntity(firstGeneration, out _));
    }

    [Fact]
    public void DirectEntityQueryUsesMapLayerFactionSelfAndDistanceSquaredFilters()
    {
        var grid = new ObserverGrid(16, 4, 8, cellSize: 4);
        EntityId self = Id(0);
        EntityId allowed = Id(1);
        EntityId excludedFaction = Id(2);
        EntityId outsideCircle = Id(3);
        EntityId otherMap = Id(4);
        Assert.True(grid.TryAddEntity(Entry(self, 1, 5, 5, SpatialLayer.Monster, 0b01)));
        Assert.True(grid.TryAddEntity(Entry(allowed, 1, 8, 9, SpatialLayer.Player, 0b01)));
        Assert.True(grid.TryAddEntity(Entry(excludedFaction, 1, 6, 5, SpatialLayer.Monster, 0b10)));
        Assert.True(grid.TryAddEntity(Entry(outsideCircle, 1, 9, 9, SpatialLayer.Monster, 0b01)));
        Assert.True(grid.TryAddEntity(Entry(otherMap, 2, 5, 5, SpatialLayer.Player, 0b01)));

        Span<SpatialEntry> destination = stackalloc SpatialEntry[8];
        SpatialQueryResult result = grid.QueryEntities(
            new SpatialQuery(
                1,
                5,
                5,
                5,
                SpatialLayer.Player | SpatialLayer.Monster,
                self,
                0b10),
            destination);

        Assert.Equal(1, result.MatchedCount);
        Assert.Equal(allowed, destination[0].Entity);
    }

    [Fact]
    public void LeaveAndReenterWithinTickCoalesceToChangedDelta()
    {
        var grid = new ObserverGrid(16, 4, 8);
        EntityId observer = Id(0);
        EntityId entity = Id(1);
        Assert.True(grid.TryAddEntity(Entry(entity, 1, 1, 1)));
        Assert.True(grid.TryAddObserver(Observe(observer, 1, 1, 1, 2)));
        DrainAll(grid, observer);

        Assert.True(grid.TryUpdateEntity(entity, 1, 20, 20, SpatialLayer.Monster));
        Assert.True(grid.TryUpdateEntity(entity, 1, 2, 2, SpatialLayer.Monster));
        VisibilityDelta changed = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Changed, changed.Kind);
        Assert.Equal(2, changed.Entry.X);
    }

    [Fact]
    public void BoundedDeltaBufferReportsOverflowAndSupportsSnapshotResync()
    {
        var grid = new ObserverGrid(16, 4, maxPendingDeltasPerObserver: 2);
        EntityId observer = Id(0);
        Assert.True(grid.TryAddObserver(Observe(observer, 1, 0, 0, 10)));
        for (int i = 1; i <= 4; i++)
        {
            Assert.True(grid.TryAddEntity(Entry(Id(i), 1, i, 0)));
        }

        Span<VisibilityDelta> one = stackalloc VisibilityDelta[1];
        VisibilityDeltaDrainResult result = grid.Drain(observer, one);
        Assert.Equal(1, result.WrittenCount);
        Assert.Equal(1, result.RemainingCount);
        Assert.Equal(2, result.DroppedCount);
        Assert.True(result.RequiresResync);

        Span<SpatialEntry> snapshot = stackalloc SpatialEntry[3];
        VisibilitySnapshotResult snapshotResult = grid.CopyVisible(observer, snapshot);
        Assert.Equal(4, snapshotResult.MatchedCount);
        Assert.Equal(3, snapshotResult.WrittenCount);
        Assert.True(snapshotResult.Truncated);
        Assert.True(grid.AcknowledgeResync(observer));
        Assert.False(grid.Drain(observer, one).RequiresResync);
    }

    [Fact]
    public void RandomizedStateMatchesNaiveSquareVisibility()
    {
        const int entityCount = 48;
        var grid = new ObserverGrid(128, 8, 128, cellSize: 5);
        EntityId observer = Id(0);
        var random = new Random(1739);
        var expected = new Dictionary<EntityId, SpatialEntry>();
        for (int i = 1; i <= entityCount; i++)
        {
            EntityId id = Id(i);
            SpatialEntry entry = Entry(id, random.Next(1, 3), random.Next(-20, 21), random.Next(-20, 21));
            expected.Add(id, entry);
            Assert.True(grid.TryAddEntity(entry));
        }

        ObserverRegistration registration = Observe(observer, 1, 0, 0, 7);
        Assert.True(grid.TryAddObserver(registration));
        DrainAll(grid, observer);

        Span<SpatialEntry> actualBuffer = stackalloc SpatialEntry[entityCount];
        for (int step = 0; step < 500; step++)
        {
            if (step % 7 == 0)
            {
                registration = registration with
                {
                    MapId = random.Next(1, 3),
                    X = random.Next(-15, 16),
                    Y = random.Next(-15, 16),
                    ViewRange = random.Next(1, 10)
                };
                Assert.True(grid.TryUpdateObserver(registration));
            }
            else
            {
                int index = random.Next(1, entityCount + 1);
                EntityId id = Id(index);
                SpatialEntry old = expected[id];
                SpatialEntry current = old with
                {
                    MapId = random.Next(1, 3),
                    X = random.Next(-25, 26),
                    Y = random.Next(-25, 26)
                };
                expected[id] = current;
                Assert.True(grid.TryUpdateEntity(id, current.MapId, current.X, current.Y, current.Layer));
            }

            DrainAll(grid, observer);
            VisibilitySnapshotResult actualResult = grid.CopyVisible(observer, actualBuffer);
            EntityId[] actual = actualBuffer[..actualResult.WrittenCount].ToArray()
                .Select(entry => entry.Entity)
                .OrderBy(id => id.Packed)
                .ToArray();
            EntityId[] naive = expected.Values
                .Where(entry => entry.MapId == registration.MapId &&
                                Math.Abs(entry.X - registration.X) <= registration.ViewRange &&
                                Math.Abs(entry.Y - registration.Y) <= registration.ViewRange)
                .Select(entry => entry.Entity)
                .OrderBy(id => id.Packed)
                .ToArray();
            Assert.Equal(naive, actual);
        }
    }

    [Fact]
    public void TouchEntityAndObserverProduceChangedWithoutStructuralMovement()
    {
        var grid = new ObserverGrid(16, 4, 16);
        EntityId observer = Id(0);
        EntityId candidate = Id(1);
        Assert.True(grid.TryAddEntity(Entry(candidate, 1, 3, 3)));
        Assert.True(grid.TryAddObserver(Observe(observer, 1, 2, 2, 4)));
        DrainAll(grid, observer);

        Assert.True(grid.TryTouchEntity(candidate));
        VisibilityDelta entityDelta = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Changed, entityDelta.Kind);
        Assert.Equal(candidate, entityDelta.Entry.Entity);

        Assert.True(grid.TryTouchObserver(observer));
        VisibilityDelta observerDelta = DrainSingle(grid, observer);
        Assert.Equal(VisibilityDeltaKind.Changed, observerDelta.Kind);
        Assert.Equal(candidate, observerDelta.Entry.Entity);
    }

    [Fact]
    public void TouchRejectsMissingHandlesAndDoesNotAffectUnrelatedObservers()
    {
        var grid = new ObserverGrid(16, 4, 16);
        EntityId nearObserver = Id(0);
        EntityId farObserver = Id(2);
        EntityId candidate = Id(1);
        Assert.True(grid.TryAddEntity(Entry(candidate, 1, 3, 3)));
        Assert.True(grid.TryAddObserver(Observe(nearObserver, 1, 2, 2, 4)));
        Assert.True(grid.TryAddObserver(Observe(farObserver, 1, 30, 30, 2)));
        DrainAll(grid, nearObserver);
        DrainAll(grid, farObserver);

        Assert.False(grid.TryTouchEntity(Id(15)));
        Assert.False(grid.TryTouchObserver(Id(3)));
        Assert.True(grid.TryTouchEntity(candidate));
        Assert.Single(DrainAll(grid, nearObserver));
        Assert.Empty(DrainAll(grid, farObserver));
    }

    [Fact]
    public void SteadyEntityAndObserverUpdatesAllocateZeroBytesAfterWarmup()
    {
        var grid = new ObserverGrid(64, 8, 64);
        EntityId observer = Id(0);
        for (int i = 1; i <= 32; i++)
        {
            Assert.True(grid.TryAddEntity(Entry(Id(i), 1, i % 8, i / 8)));
        }

        ObserverRegistration registration = Observe(observer, 1, 3, 2, 12);
        Assert.True(grid.TryAddObserver(registration));
        DrainAll(grid, observer);
        for (int i = 0; i < 10; i++)
        {
            Assert.True(grid.TryUpdateEntity(Id(1), 1, 1, 0, SpatialLayer.Monster));
            Assert.True(grid.TryUpdateObserver(registration));
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            Assert.True(grid.TryUpdateEntity(Id(1), 1, 1, 0, SpatialLayer.Monster));
            Assert.True(grid.TryUpdateObserver(registration));
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
    }

    private static EntityId Id(int index) => new(index, 1);

    private static SpatialEntry Entry(
        EntityId id,
        int mapId,
        int x,
        int y,
        SpatialLayer layer = SpatialLayer.Monster,
        uint faction = 0) => new(id, id.Index + 1000, mapId, x, y, layer, faction);

    private static ObserverRegistration Observe(EntityId observer, int mapId, int x, int y, int range) =>
        new(observer, mapId, x, y, range, SpatialLayer.Monster, observer);

    private static VisibilityDelta DrainSingle(ObserverGrid grid, EntityId observer)
    {
        Span<VisibilityDelta> buffer = stackalloc VisibilityDelta[2];
        VisibilityDeltaDrainResult result = grid.Drain(observer, buffer);
        Assert.Equal(1, result.WrittenCount);
        return buffer[0];
    }

    private static VisibilityDelta[] DrainAll(ObserverGrid grid, EntityId observer)
    {
        Span<VisibilityDelta> buffer = stackalloc VisibilityDelta[128];
        VisibilityDeltaDrainResult result = grid.Drain(observer, buffer);
        Assert.Equal(0, result.RemainingCount);
        Assert.False(result.RequiresResync);
        return buffer[..result.WrittenCount].ToArray();
    }
}
