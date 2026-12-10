namespace GameSvr.Simulation;

[Flags]
public enum SpatialCellLayer : byte
{
    None = 0,
    TerrainBlocked = 1 << 0,
    Door = 1 << 1,
    ClosedDoor = 1 << 2,
    DynamicOccupant = 1 << 3,
    GroundItem = 1 << 4,
    All = byte.MaxValue
}

public enum SpatialTerrainKind : byte
{
    Walkable = 0,
    HighWall = 1,
    LowWall = 2
}

public readonly record struct SpatialCellSnapshot(
    int X,
    int Y,
    SpatialTerrainKind Terrain,
    SpatialCellLayer Layers)
{
    public bool IsTerrainWalkable => Terrain == SpatialTerrainKind.Walkable;

    public bool IsBlocked =>
        (Layers & (SpatialCellLayer.TerrainBlocked | SpatialCellLayer.ClosedDoor | SpatialCellLayer.DynamicOccupant)) != 0;
}

/// <summary>
/// Compact per-map cell layers. Terrain and presence flags use two byte arrays, while object identity and
/// neighborhood entity queries stay in <see cref="UniformGridSpatialIndex"/>. The owner map is the single writer.
/// </summary>
public sealed class LayeredSpatialCellIndex
{
    private readonly SpatialTerrainKind[] _terrain;
    private readonly SpatialCellLayer[] _layers;
    private long _navigationVersion = 1;

    public LayeredSpatialCellIndex(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        Width = width;
        Height = height;
        _terrain = new SpatialTerrainKind[checked(width * height)];
        _layers = new SpatialCellLayer[_terrain.Length];
    }

    public int Width { get; }

    public int Height { get; }

    public int CellCount => _terrain.Length;

    public long NavigationVersion => Volatile.Read(ref _navigationVersion);

    public bool Contains(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    public bool TrySetTerrain(int x, int y, SpatialTerrainKind terrain)
    {
        if (!TryGetOffset(x, y, out int offset))
        {
            return false;
        }

        SpatialTerrainKind previous = _terrain[offset];
        _terrain[offset] = terrain;
        if (terrain == SpatialTerrainKind.Walkable)
        {
            _layers[offset] &= ~SpatialCellLayer.TerrainBlocked;
        }
        else
        {
            _layers[offset] |= SpatialCellLayer.TerrainBlocked;
        }
        if (previous != terrain)
        {
            Interlocked.Increment(ref _navigationVersion);
        }
        return true;
    }

    public bool TrySetLayer(int x, int y, SpatialCellLayer layer, bool present)
    {
        if (!TryGetOffset(x, y, out int offset) || layer == SpatialCellLayer.None)
        {
            return false;
        }

        SpatialCellLayer mutable = layer & ~SpatialCellLayer.TerrainBlocked;
        bool wasClosed = (_layers[offset] & SpatialCellLayer.ClosedDoor) != 0;
        if (present)
        {
            _layers[offset] |= mutable;
            if ((mutable & SpatialCellLayer.ClosedDoor) != 0)
            {
                _layers[offset] |= SpatialCellLayer.Door;
            }
        }
        else
        {
            _layers[offset] &= ~mutable;
            if ((mutable & SpatialCellLayer.Door) != 0)
            {
                _layers[offset] &= ~SpatialCellLayer.ClosedDoor;
            }
        }
        bool isClosed = (_layers[offset] & SpatialCellLayer.ClosedDoor) != 0;
        if (wasClosed != isClosed)
        {
            Interlocked.Increment(ref _navigationVersion);
        }
        return true;
    }

    public bool TryGet(int x, int y, out SpatialCellSnapshot snapshot)
    {
        if (!TryGetOffset(x, y, out int offset))
        {
            snapshot = default;
            return false;
        }

        snapshot = new SpatialCellSnapshot(x, y, _terrain[offset], _layers[offset]);
        return true;
    }

    public bool HasLayer(int x, int y, SpatialCellLayer layers)
    {
        return TryGetOffset(x, y, out int offset) && (_layers[offset] & layers) != 0;
    }

    public bool IsWalkable(int x, int y, bool includeClosedDoor = true, bool includeDynamicOccupant = true)
    {
        if (!TryGetOffset(x, y, out int offset) || _terrain[offset] != SpatialTerrainKind.Walkable)
        {
            return false;
        }

        SpatialCellLayer blockers = SpatialCellLayer.None;
        if (includeClosedDoor)
        {
            blockers |= SpatialCellLayer.ClosedDoor;
        }
        if (includeDynamicOccupant)
        {
            blockers |= SpatialCellLayer.DynamicOccupant;
        }
        return (_layers[offset] & blockers) == 0;
    }

    public bool TryCopyNavigationWalkability(Span<byte> destination, out long version)
    {
        if (destination.Length < _terrain.Length)
        {
            version = NavigationVersion;
            return false;
        }

        version = NavigationVersion;
        for (int offset = 0; offset < _terrain.Length; offset++)
        {
            destination[offset] = _terrain[offset] == SpatialTerrainKind.Walkable &&
                                  (_layers[offset] & SpatialCellLayer.ClosedDoor) == 0
                ? (byte)1
                : (byte)0;
        }
        return version == NavigationVersion;
    }

    public bool AnyInRectangle(int minX, int minY, int maxX, int maxY, SpatialCellLayer layers)
    {
        if (layers == SpatialCellLayer.None || maxX < minX || maxY < minY)
        {
            return false;
        }

        int startX = Math.Max(0, minX);
        int startY = Math.Max(0, minY);
        int endX = Math.Min(Width - 1, maxX);
        int endY = Math.Min(Height - 1, maxY);
        if (startX > endX || startY > endY)
        {
            return false;
        }

        for (int x = startX; x <= endX; x++)
        {
            int offset = x * Height + startY;
            for (int y = startY; y <= endY; y++, offset++)
            {
                if ((_layers[offset] & layers) != 0)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public int CountInRectangle(int minX, int minY, int maxX, int maxY, SpatialCellLayer layers)
    {
        if (layers == SpatialCellLayer.None || maxX < minX || maxY < minY)
        {
            return 0;
        }

        int startX = Math.Max(0, minX);
        int startY = Math.Max(0, minY);
        int endX = Math.Min(Width - 1, maxX);
        int endY = Math.Min(Height - 1, maxY);
        if (startX > endX || startY > endY)
        {
            return 0;
        }

        var count = 0;
        for (int x = startX; x <= endX; x++)
        {
            int offset = x * Height + startY;
            for (int y = startY; y <= endY; y++, offset++)
            {
                if ((_layers[offset] & layers) != 0)
                {
                    count++;
                }
            }
        }
        return count;
    }

    private bool TryGetOffset(int x, int y, out int offset)
    {
        if (!Contains(x, y))
        {
            offset = -1;
            return false;
        }

        offset = x * Height + y;
        return true;
    }
}
