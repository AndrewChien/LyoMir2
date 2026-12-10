using GameSvr.Simulation;

namespace GameSvr
{
    /// <summary>
    /// 可见的地图物品
    /// </summary>
    public class VisibleMapItem
    {
        public int nX;
        public int nY;
        public MapItem MapItem;
        public string sName;
        public ushort wLooks;
        public int nVisibleFlag;
    }

    /// <summary>
    /// 地图上的对象
    /// </summary>
    public class CellObject
    {
        public CellType CellType;
        public object CellObj;
        public int dwAddTime;
        public bool boObjectDisPose;
    }

    public enum CellType : byte
    {
        OS_EVENTOBJECT = 1,
        OS_MOVINGOBJECT = 2,
        OS_ITEMOBJECT = 3,
        OS_GATEOBJECT = 4,
        OS_MAPEVENT = 5,
        OS_DOOR = 6,
        OS_ROON = 7
    }

    public enum CellAttribute : byte
    {
        /// <summary>
        /// 可以走动
        /// </summary>
        Walk = 0,
        HighWall = 1,
        LowWall = 2
    }

    public class MapCellinfo
    {
        private CellAttribute _attribute;
        private LayeredSpatialCellIndex _spatialIndex;
        private int _spatialX;
        private int _spatialY;

        public static MapCellinfo LowWall => new() { Attribute = CellAttribute.LowWall };
        public static MapCellinfo HighWall => new() { Attribute = CellAttribute.HighWall };

        public bool Valid => Attribute == CellAttribute.Walk;

        public CellAttribute Attribute
        {
            get => _attribute;
            set
            {
                _attribute = value;
                _spatialIndex?.TrySetTerrain(_spatialX, _spatialY, ToSpatialTerrain(value));
            }
        }

        /// <summary>
        /// 对象数量
        /// </summary>
        public int Count => ObjList?.Count ?? 0;

        public IList<CellObject> ObjList;

        public void Add(CellObject @object)
        {
            ArgumentNullException.ThrowIfNull(@object);
            ObjList ??= new List<CellObject>();
            ObjList.Add(@object);
            RefreshLayer(@object.CellType);
        }

        public void Remove(int idx)
        {
            CellType type = ObjList[idx].CellType;
            ObjList.RemoveAt(idx);
            RefreshLayer(type);
        }

        public void Dispose()
        {
            ObjList?.Clear();
            ObjList = null;
            _spatialIndex?.TrySetLayer(_spatialX, _spatialY,
                SpatialCellLayer.Door | SpatialCellLayer.ClosedDoor |
                SpatialCellLayer.DynamicOccupant | SpatialCellLayer.GroundItem,
                false);
        }

        internal void BindSpatialIndex(LayeredSpatialCellIndex spatialIndex, int x, int y)
        {
            _spatialIndex = spatialIndex ?? throw new ArgumentNullException(nameof(spatialIndex));
            _spatialX = x;
            _spatialY = y;
            _spatialIndex.TrySetTerrain(x, y, ToSpatialTerrain(Attribute));
            RefreshLayer(CellType.OS_DOOR);
            RefreshLayer(CellType.OS_MOVINGOBJECT);
            RefreshLayer(CellType.OS_ITEMOBJECT);
        }

        internal void RefreshDoorLayer()
        {
            RefreshLayer(CellType.OS_DOOR);
        }

        private void RefreshLayer(CellType type)
        {
            if (_spatialIndex == null)
            {
                return;
            }

            SpatialCellLayer layer = type switch
            {
                CellType.OS_DOOR => SpatialCellLayer.Door,
                CellType.OS_MOVINGOBJECT => SpatialCellLayer.DynamicOccupant,
                CellType.OS_ITEMOBJECT => SpatialCellLayer.GroundItem,
                _ => SpatialCellLayer.None
            };
            if (layer == SpatialCellLayer.None)
            {
                return;
            }

            bool present = false;
            bool closedDoor = false;
            if (ObjList != null)
            {
                for (var index = 0; index < ObjList.Count; index++)
                {
                    CellObject candidate = ObjList[index];
                    if (candidate?.CellType != type)
                    {
                        continue;
                    }

                    present = true;
                    if (type == CellType.OS_DOOR &&
                        candidate.CellObj is SystemModule.TDoorInfo door &&
                        door.Status != null &&
                        !door.Status.boOpened)
                    {
                        closedDoor = true;
                    }
                }
            }

            _spatialIndex.TrySetLayer(_spatialX, _spatialY, layer, present);
            if (type == CellType.OS_DOOR)
            {
                _spatialIndex.TrySetLayer(_spatialX, _spatialY, SpatialCellLayer.ClosedDoor, closedDoor);
            }
        }

        private static SpatialTerrainKind ToSpatialTerrain(CellAttribute attribute) => attribute switch
        {
            CellAttribute.HighWall => SpatialTerrainKind.HighWall,
            CellAttribute.LowWall => SpatialTerrainKind.LowWall,
            _ => SpatialTerrainKind.Walkable
        };

        public MapCellinfo()
        {
            ObjList = new List<CellObject>();
            Attribute = CellAttribute.Walk;
        }
    }

    public class PointInfo
    {
        public short nX;
        public short nY;

        public PointInfo(short x, short y)
        {
            nX = x;
            nY = y;
        }
    }

    public class TRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public TRect(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }
    }
}