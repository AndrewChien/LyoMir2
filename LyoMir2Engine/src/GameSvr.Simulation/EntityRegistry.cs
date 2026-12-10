namespace GameSvr.Simulation;

/// <summary>
/// Single-writer entity slot registry. Destroying an entity advances its generation before the slot can be reused.
/// </summary>
public sealed class EntityRegistry
{
    private const int MinimumCapacity = 16;
    private uint[] _generations;
    private bool[] _alive;
    private int[] _freeIndices;
    private int _freeCount;
    private int _nextIndex;

    public EntityRegistry(int initialCapacity = MinimumCapacity)
    {
        if (initialCapacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        var capacity = Math.Max(MinimumCapacity, initialCapacity);
        _generations = new uint[capacity];
        _alive = new bool[capacity];
        _freeIndices = new int[capacity];
    }

    public int AliveCount { get; private set; }

    public int Capacity => _generations.Length;

    public EntityId Create()
    {
        int index;
        if (_freeCount > 0)
        {
            index = _freeIndices[--_freeCount];
        }
        else
        {
            index = _nextIndex++;
            EnsureCapacity(_nextIndex);
        }

        var generation = _generations[index];
        if (generation == 0)
        {
            generation = 1;
            _generations[index] = generation;
        }

        _alive[index] = true;
        AliveCount++;
        return new EntityId(index, generation);
    }

    public bool Destroy(EntityId entity)
    {
        if (!IsAlive(entity))
        {
            return false;
        }

        _alive[entity.Index] = false;
        _generations[entity.Index] = NextGeneration(entity.Generation);
        EnsureFreeCapacity(_freeCount + 1);
        _freeIndices[_freeCount++] = entity.Index;
        AliveCount--;
        return true;
    }

    public bool IsAlive(EntityId entity) =>
        entity.IsValid &&
        (uint)entity.Index < (uint)_nextIndex &&
        _alive[entity.Index] &&
        _generations[entity.Index] == entity.Generation;

    public void ValidateAlive(EntityId entity)
    {
        if (!IsAlive(entity))
        {
            throw new InvalidOperationException($"Entity handle is stale or invalid: {entity}.");
        }
    }

    private static uint NextGeneration(uint generation)
    {
        generation++;
        return generation == 0 ? 1u : generation;
    }

    private void EnsureCapacity(int required)
    {
        if (required <= _generations.Length)
        {
            return;
        }

        var capacity = checked(_generations.Length * 2);
        while (capacity < required)
        {
            capacity = checked(capacity * 2);
        }

        Array.Resize(ref _generations, capacity);
        Array.Resize(ref _alive, capacity);
        Array.Resize(ref _freeIndices, capacity);
    }

    private void EnsureFreeCapacity(int required)
    {
        if (required <= _freeIndices.Length)
        {
            return;
        }

        Array.Resize(ref _freeIndices, checked(_freeIndices.Length * 2));
    }
}