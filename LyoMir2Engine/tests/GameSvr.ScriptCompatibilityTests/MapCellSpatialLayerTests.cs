using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MapCellSpatialLayerTests
{
    [Fact]
    public void MapCellMutationsKeepDynamicAndGroundItemLayersSynchronized()
    {
        var layers = new LayeredSpatialCellIndex(4, 4);
        var cell = new MapCellinfo();
        cell.BindSpatialIndex(layers, 2, 3);

        var moving = new CellObject { CellType = CellType.OS_MOVINGOBJECT, CellObj = new object() };
        var item = new CellObject { CellType = CellType.OS_ITEMOBJECT, CellObj = new object() };
        cell.Add(moving);
        cell.Add(item);

        Assert.True(layers.HasLayer(2, 3, SpatialCellLayer.DynamicOccupant));
        Assert.True(layers.HasLayer(2, 3, SpatialCellLayer.GroundItem));

        cell.Remove(0);
        Assert.False(layers.HasLayer(2, 3, SpatialCellLayer.DynamicOccupant));
        Assert.True(layers.HasLayer(2, 3, SpatialCellLayer.GroundItem));

        cell.Dispose();
        Assert.False(layers.HasLayer(2, 3,
            SpatialCellLayer.DynamicOccupant | SpatialCellLayer.GroundItem));
    }

    [Fact]
    public void TerrainAndSharedDoorStatusStaySynchronized()
    {
        var layers = new LayeredSpatialCellIndex(3, 3);
        var cell = new MapCellinfo();
        cell.BindSpatialIndex(layers, 1, 1);

        cell.Attribute = CellAttribute.LowWall;
        Assert.True(layers.HasLayer(1, 1, SpatialCellLayer.TerrainBlocked));
        Assert.False(layers.IsWalkable(1, 1));

        cell.Attribute = CellAttribute.Walk;
        var status = new TDoorStatus { boOpened = false };
        var door = new TDoorInfo { nX = 1, nY = 1, Status = status };
        cell.Add(new CellObject { CellType = CellType.OS_DOOR, CellObj = door });

        Assert.True(layers.HasLayer(1, 1, SpatialCellLayer.Door));
        Assert.True(layers.HasLayer(1, 1, SpatialCellLayer.ClosedDoor));

        status.boOpened = true;
        cell.RefreshDoorLayer();
        Assert.True(layers.HasLayer(1, 1, SpatialCellLayer.Door));
        Assert.False(layers.HasLayer(1, 1, SpatialCellLayer.ClosedDoor));
        Assert.True(layers.IsWalkable(1, 1));
    }
}
