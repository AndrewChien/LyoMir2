namespace GameSvr.Simulation;

[Flags]
public enum SpatialLayer : ushort
{
    None = 0,
    Monster = 1 << 0,
    Player = 1 << 1,
    GroundItem = 1 << 2,
    MagicEffect = 1 << 3,
    Projectile = 1 << 4,
    DynamicObstacle = 1 << 5,
    All = ushort.MaxValue
}

public readonly record struct SpatialEntry(
    EntityId Entity,
    int ExternalObjectId,
    int MapId,
    int X,
    int Y,
    SpatialLayer Layer,
    uint FactionMask = 0);

public readonly record struct SpatialQuery(
    int MapId,
    int CenterX,
    int CenterY,
    int Radius,
    SpatialLayer Layers,
    EntityId ExcludedEntity = default,
    uint ExcludedFactionMask = 0);

public readonly record struct SpatialQueryResult(int MatchedCount, int WrittenCount)
{
    public bool Truncated => WrittenCount < MatchedCount;
}

public interface ISpatialIndex
{
    int Count { get; }

    int CellSize { get; }

    bool TryAdd(in SpatialEntry entry);

    bool TryUpdate(EntityId entity, int mapId, int x, int y, SpatialLayer layer, uint factionMask = 0);

    bool TryRemove(EntityId entity);

    bool TryGet(EntityId entity, out SpatialEntry entry);

    SpatialQueryResult Query(in SpatialQuery query, Span<SpatialEntry> destination);
}

/// <summary>
/// Single-writer uniform-grid index. Buckets use intrusive arrays keyed by EntityId.Index, so movement,
/// removal and bounded neighborhood queries do not allocate. Callers choose stackalloc or pooled result storage.
/// </summary>
public sealed class UniformGridSpatialIndex : ISpatialIndex
{
    public const int DefaultCellSize = 8;

    private readonly Dictionary<SpatialCellKey, int> _heads;
    private SpatialEntry[] _entries;
    private SpatialCellKey[] _cells;
    private int[] _next;
    private int[] _previous;
    private bool[] _occupied;

    public UniformGridSpatialIndex(int initialCapacity = 1024, int cellSize = DefaultCellSize)
    {
        if (initialCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        if (cellSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        }

        CellSize = cellSize;
        _heads = new Dictionary<SpatialCellKey, int>(Math.Max(16, initialCapacity / 4));
        _entries = new SpatialEntry[initialCapacity];
        _cells = new SpatialCellKey[initialCapacity];
        _next = new int[initialCapacity];
        _previous = new int[initialCapacity];
        _occupied = new bool[initialCapacity];
        Array.Fill(_next, -1);
        Array.Fill(_previous, -1);
    }

    public int Count { get; private set; }

    public int CellSize { get; }

    public bool TryAdd(in SpatialEntry entry)
    {
        if (!entry.Entity.IsValid || entry.Layer == SpatialLayer.None)
        {
            return false;
        }

        EnsureCapacity(entry.Entity.Index + 1);
        int index = entry.Entity.Index;
        if (_occupied[index])
        {
            return false;
        }

        SpatialCellKey cell = GetCell(entry.MapId, entry.X, entry.Y);
        Link(index, cell);
        _entries[index] = entry;
        _occupied[index] = true;
        Count++;
        return true;
    }

    public bool TryUpdate(EntityId entity, int mapId, int x, int y, SpatialLayer layer, uint factionMask = 0)
    {
        if (!TryGet(entity, out SpatialEntry existing) || layer == SpatialLayer.None)
        {
            return false;
        }

        SpatialCellKey newCell = GetCell(mapId, x, y);
        if (_cells[entity.Index] != newCell)
        {
            Unlink(entity.Index);
            Link(entity.Index, newCell);
        }

        _entries[entity.Index] = existing with
        {
            MapId = mapId,
            X = x,
            Y = y,
            Layer = layer,
            FactionMask = factionMask
        };
        return true;
    }

    public bool TryRemove(EntityId entity)
    {
        if (!TryGet(entity, out _))
        {
            return false;
        }

        int index = entity.Index;
        Unlink(index);
        _entries[index] = default;
        _occupied[index] = false;
        Count--;
        return true;
    }

    public bool TryGet(EntityId entity, out SpatialEntry entry)
    {
        if (entity.IsValid &&
            (uint)entity.Index < (uint)_occupied.Length &&
            _occupied[entity.Index] &&
            _entries[entity.Index].Entity == entity)
        {
            entry = _entries[entity.Index];
            return true;
        }

        entry = default;
        return false;
    }

    public SpatialQueryResult Query(in SpatialQuery query, Span<SpatialEntry> destination)
    {
        if (query.Radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(query), "Spatial query radius cannot be negative.");
        }

        if (query.Layers == SpatialLayer.None)
        {
            return default;
        }

        int minCellX = FloorDivide((long)query.CenterX - query.Radius, CellSize);
        int maxCellX = FloorDivide((long)query.CenterX + query.Radius, CellSize);
        int minCellY = FloorDivide((long)query.CenterY - query.Radius, CellSize);
        int maxCellY = FloorDivide((long)query.CenterY + query.Radius, CellSize);
        long radiusSquared = (long)query.Radius * query.Radius;
        int matched = 0;
        int written = 0;

        for (int cellY = minCellY; cellY <= maxCellY; cellY++)
        {
            for (int cellX = minCellX; cellX <= maxCellX; cellX++)
            {
                if (!_heads.TryGetValue(new SpatialCellKey(query.MapId, cellX, cellY), out int index))
                {
                    continue;
                }

                while (index >= 0)
                {
                    SpatialEntry entry = _entries[index];
                    int next = _next[index];
                    if ((entry.Layer & query.Layers) != 0 &&
                        entry.Entity != query.ExcludedEntity &&
                        (query.ExcludedFactionMask == 0 || (entry.FactionMask & query.ExcludedFactionMask) == 0))
                    {
                        long deltaX = (long)entry.X - query.CenterX;
                        long deltaY = (long)entry.Y - query.CenterY;
                        if (deltaX * deltaX + deltaY * deltaY <= radiusSquared)
                        {
                            matched++;
                            if (written < destination.Length)
                            {
                                destination[written++] = entry;
                            }
                        }
                    }

                    index = next;
                }
            }
        }

        return new SpatialQueryResult(matched, written);
    }

    private void Link(int index, SpatialCellKey cell)
    {
        int head = _heads.GetValueOrDefault(cell, -1);
        _cells[index] = cell;
        _previous[index] = -1;
        _next[index] = head;
        if (head >= 0)
        {
            _previous[head] = index;
        }

        _heads[cell] = index;
    }

    private void Unlink(int index)
    {
        SpatialCellKey cell = _cells[index];
        int previous = _previous[index];
        int next = _next[index];
        if (previous >= 0)
        {
            _next[previous] = next;
        }
        else if (next >= 0)
        {
            _heads[cell] = next;
        }
        else
        {
            _heads.Remove(cell);
        }

        if (next >= 0)
        {
            _previous[next] = previous;
        }

        _next[index] = -1;
        _previous[index] = -1;
        _cells[index] = default;
    }

    private SpatialCellKey GetCell(int mapId, int x, int y) =>
        new(mapId, FloorDivide(x, CellSize), FloorDivide(y, CellSize));

    private static int FloorDivide(long value, int divisor)
    {
        long quotient = value / divisor;
        long remainder = value % divisor;
        if (remainder < 0)
        {
            quotient--;
        }

        return checked((int)quotient);
    }

    private void EnsureCapacity(int required)
    {
        if (required <= _entries.Length)
        {
            return;
        }

        int oldCapacity = _entries.Length;
        int capacity = checked(oldCapacity * 2);
        while (capacity < required)
        {
            capacity = checked(capacity * 2);
        }

        Array.Resize(ref _entries, capacity);
        Array.Resize(ref _cells, capacity);
        Array.Resize(ref _next, capacity);
        Array.Resize(ref _previous, capacity);
        Array.Resize(ref _occupied, capacity);
        Array.Fill(_next, -1, oldCapacity, capacity - oldCapacity);
        Array.Fill(_previous, -1, oldCapacity, capacity - oldCapacity);
    }

    private readonly record struct SpatialCellKey(int MapId, int X, int Y);
}
