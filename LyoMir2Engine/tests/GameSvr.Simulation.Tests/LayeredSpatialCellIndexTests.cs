using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class LayeredSpatialCellIndexTests
{
    [Fact]
    public void StoresTerrainDoorsDynamicOccupantsAndGroundItemsAsIndependentLayers()
    {
        var index = new LayeredSpatialCellIndex(16, 12);

        Assert.True(index.TrySetTerrain(3, 4, SpatialTerrainKind.HighWall));
        Assert.True(index.TrySetLayer(5, 6, SpatialCellLayer.ClosedDoor, true));
        Assert.True(index.TrySetLayer(7, 8, SpatialCellLayer.DynamicOccupant, true));
        Assert.True(index.TrySetLayer(7, 8, SpatialCellLayer.GroundItem, true));

        Assert.True(index.TryGet(3, 4, out SpatialCellSnapshot terrain));
        Assert.Equal(SpatialTerrainKind.HighWall, terrain.Terrain);
        Assert.True((terrain.Layers & SpatialCellLayer.TerrainBlocked) != 0);
        Assert.False(index.IsWalkable(3, 4));

        Assert.True(index.TryGet(5, 6, out SpatialCellSnapshot door));
        Assert.True((door.Layers & SpatialCellLayer.Door) != 0);
        Assert.True((door.Layers & SpatialCellLayer.ClosedDoor) != 0);
        Assert.False(index.IsWalkable(5, 6));
        Assert.True(index.IsWalkable(5, 6, includeClosedDoor: false));

        Assert.True(index.TryGet(7, 8, out SpatialCellSnapshot occupied));
        Assert.True((occupied.Layers & SpatialCellLayer.DynamicOccupant) != 0);
        Assert.True((occupied.Layers & SpatialCellLayer.GroundItem) != 0);
        Assert.False(index.IsWalkable(7, 8));
        Assert.True(index.IsWalkable(7, 8, includeDynamicOccupant: false));
    }

    [Fact]
    public void ClearingDoorAlsoClearsClosedDoorButDoesNotTouchOtherLayers()
    {
        var index = new LayeredSpatialCellIndex(8, 8);
        Assert.True(index.TrySetLayer(2, 2,
            SpatialCellLayer.ClosedDoor | SpatialCellLayer.DynamicOccupant | SpatialCellLayer.GroundItem,
            true));

        Assert.True(index.TrySetLayer(2, 2, SpatialCellLayer.Door, false));
        Assert.True(index.TryGet(2, 2, out SpatialCellSnapshot snapshot));

        Assert.False((snapshot.Layers & SpatialCellLayer.Door) != 0);
        Assert.False((snapshot.Layers & SpatialCellLayer.ClosedDoor) != 0);
        Assert.True((snapshot.Layers & SpatialCellLayer.DynamicOccupant) != 0);
        Assert.True((snapshot.Layers & SpatialCellLayer.GroundItem) != 0);
    }

    [Fact]
    public void RectangleQueriesAreBoundedAndAllocationFreeInSteadyState()
    {
        var index = new LayeredSpatialCellIndex(32, 24);
        Assert.True(index.TrySetLayer(0, 0, SpatialCellLayer.ClosedDoor, true));
        Assert.True(index.TrySetLayer(31, 23, SpatialCellLayer.GroundItem, true));
        Assert.True(index.TrySetLayer(12, 10, SpatialCellLayer.DynamicOccupant, true));

        Assert.True(index.AnyInRectangle(-4, -4, 1, 1, SpatialCellLayer.ClosedDoor));
        Assert.False(index.AnyInRectangle(1, 1, 11, 9, SpatialCellLayer.All));
        Assert.Equal(3, index.CountInRectangle(-100, -100, 100, 100, SpatialCellLayer.All));
        Assert.Equal(1, index.CountInRectangle(30, 22, 40, 40, SpatialCellLayer.GroundItem));

        for (var warmup = 0; warmup < 16; warmup++)
        {
            _ = index.AnyInRectangle(0, 0, 31, 23, SpatialCellLayer.DynamicOccupant);
        }

        bool found = false;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var iteration = 0; iteration < 1_000; iteration++)
        {
            found |= index.AnyInRectangle(0, 0, 31, 23, SpatialCellLayer.DynamicOccupant);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(found);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void RejectsOutOfBoundsMutationsAndTreatsOutsideAsNotWalkable()
    {
        var index = new LayeredSpatialCellIndex(4, 3);

        Assert.False(index.TrySetTerrain(-1, 0, SpatialTerrainKind.LowWall));
        Assert.False(index.TrySetLayer(4, 2, SpatialCellLayer.GroundItem, true));
        Assert.False(index.TryGet(0, 3, out _));
        Assert.False(index.IsWalkable(-1, 0));
        Assert.False(index.IsWalkable(4, 0));
    }

    [Fact]
    public void NavigationSnapshotTracksTerrainAndDoorVersionButIgnoresDynamicOccupants()
    {
        var index = new LayeredSpatialCellIndex(4, 3);
        byte[] snapshot = new byte[index.CellCount];
        long initialVersion = index.NavigationVersion;

        Assert.True(index.TrySetLayer(1, 1, SpatialCellLayer.DynamicOccupant, true));
        Assert.Equal(initialVersion, index.NavigationVersion);
        Assert.True(index.TryCopyNavigationWalkability(snapshot, out long copiedVersion));
        Assert.Equal(initialVersion, copiedVersion);
        Assert.Equal(1, snapshot[1 * index.Height + 1]);

        Assert.True(index.TrySetLayer(2, 1, SpatialCellLayer.ClosedDoor, true));
        Assert.True(index.NavigationVersion > initialVersion);
        Assert.True(index.TrySetTerrain(3, 2, SpatialTerrainKind.HighWall));
        Assert.True(index.TryCopyNavigationWalkability(snapshot, out long changedVersion));
        Assert.Equal(index.NavigationVersion, changedVersion);
        Assert.Equal(0, snapshot[2 * index.Height + 1]);
        Assert.Equal(0, snapshot[3 * index.Height + 2]);
    }
}
