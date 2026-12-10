using DefaultEcs;

namespace GameSvr.Simulation;

public interface IHighVolumeEntityWorld : IDisposable
{
    HighVolumeEntityCommandBuffer StructuralChanges { get; }

    int AliveCount { get; }

    ISpatialIndex SpatialIndex { get; }

    bool TryGetEntity(HighVolumeEntityKey key, out EntityId entity);

    bool TryGetSnapshot(EntityId entity, out HighVolumeEntitySnapshot snapshot);

    StructuralPlaybackResult ApplyStructuralChanges();

    ulong ComputeStateHash();
}

/// <summary>
/// ECS storage for ground items and map effects. Legacy map cells are the shadow source or the authority-mode facade.
/// </summary>
public sealed class DefaultEcsHighVolumeEntityWorld : IHighVolumeEntityWorld
{
    private readonly World _world;
    private readonly EntityRegistry _registry;
    private readonly EntitySet _activeEntities;
    private readonly Dictionary<HighVolumeEntityKey, EntityId> _externalEntities;
    private readonly UniformGridSpatialIndex _spatialIndex;
    private Entity[] _entitiesByIndex;
    private HighVolumeEntityProjection[] _projectionsByIndex;
    private HighVolumeHashRow[] _hashRows;
    private bool _disposed;

    public DefaultEcsHighVolumeEntityWorld(int maxEntities = 4096, int structuralCapacity = 4096)
    {
        if (maxEntities <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntities));
        }

        _world = new World(maxEntities);
        _registry = new EntityRegistry(maxEntities);
        _externalEntities = new Dictionary<HighVolumeEntityKey, EntityId>(maxEntities);
        _spatialIndex = new UniformGridSpatialIndex(maxEntities);
        _entitiesByIndex = new Entity[maxEntities];
        _projectionsByIndex = new HighVolumeEntityProjection[maxEntities];
        _hashRows = new HighVolumeHashRow[maxEntities];
        StructuralChanges = new HighVolumeEntityCommandBuffer(structuralCapacity);
        _activeEntities = _world.GetEntities()
            .With<HighVolumeIdentityComponent>()
            .With<TransformComponent>()
            .With<ActiveHighVolumeEntityTag>()
            .AsSet();
    }

    public HighVolumeEntityCommandBuffer StructuralChanges { get; }

    public int AliveCount => _registry.AliveCount;

    public ISpatialIndex SpatialIndex => _spatialIndex;

    public bool TryGetEntity(HighVolumeEntityKey key, out EntityId entity) =>
        _externalEntities.TryGetValue(key, out entity) && _registry.IsAlive(entity);

    public bool TryGetSnapshot(EntityId entity, out HighVolumeEntitySnapshot snapshot)
    {
        if (!_registry.IsAlive(entity))
        {
            snapshot = default;
            return false;
        }

        HighVolumeEntityProjection projection = _projectionsByIndex[entity.Index];
        snapshot = new(
            new HighVolumeIdentityComponent
            {
                Entity = entity,
                Kind = projection.Key.Kind,
                ExternalObjectId = projection.Key.ExternalObjectId
            },
            projection.Transform,
            projection.GroundItem,
            projection.MagicEffect);
        return true;
    }

    public StructuralPlaybackResult ApplyStructuralChanges()
    {
        ThrowIfDisposed();
        var applied = 0;
        var rejected = 0;
        foreach (ref readonly HighVolumeStructuralCommand command in StructuralChanges.Commands)
        {
            bool success = command.Kind switch
            {
                HighVolumeStructuralCommandKind.Upsert => ApplyUpsert(command.Projection),
                HighVolumeStructuralCommandKind.Destroy => ApplyDestroy(command.Key),
                _ => false
            };
            if (success) applied++;
            else rejected++;
        }

        StructuralChanges.Clear();
        return new StructuralPlaybackResult(applied, rejected);
    }

    public ulong ComputeStateHash()
    {
        ThrowIfDisposed();
        EnsureHashCapacity(_externalEntities.Count);
        var count = 0;
        foreach ((HighVolumeEntityKey key, EntityId entity) in _externalEntities)
        {
            if (!_registry.IsAlive(entity)) continue;
            HighVolumeEntityProjection projection = _projectionsByIndex[entity.Index];
            _hashRows[count++] = new HighVolumeHashRow(
                key, projection.Transform, projection.GroundItem, projection.MagicEffect);
        }

        HighVolumeHashRows.Sort(_hashRows, count);
        var hash = 14695981039346656037UL;
        for (var index = 0; index < count; index++)
        {
            AddRow(ref hash, _hashRows[index]);
        }
        return hash;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _activeEntities.Dispose();
        _world.Dispose();
        _disposed = true;
    }

    internal static void AddRow(ref ulong hash, in HighVolumeHashRow row)
    {
        Add(ref hash, (int)row.Key.Kind);
        Add(ref hash, row.Key.ExternalObjectId);
        Add(ref hash, row.Transform.MapId);
        Add(ref hash, row.Transform.X);
        Add(ref hash, row.Transform.Y);
        Add(ref hash, row.Transform.Direction);
        if (row.Key.Kind == HighVolumeEntityKind.GroundItem)
        {
            Add(ref hash, row.GroundItem.Looks);
            Add(ref hash, row.GroundItem.AnimationCount);
            Add(ref hash, row.GroundItem.Flags);
            Add(ref hash, row.GroundItem.Reserved);
            Add(ref hash, row.GroundItem.Count);
            Add(ref hash, row.GroundItem.CanPickUpTick);
            Add(ref hash, row.GroundItem.PickupMode);
            Add(ref hash, row.GroundItem.PickupReleaseTick);
            Add(ref hash, row.GroundItem.OwnerObjectId);
        }
        else
        {
            Add(ref hash, row.MagicEffect.EventType);
            Add(ref hash, row.MagicEffect.EventParameter);
            Add(ref hash, row.MagicEffect.Damage);
            Add(ref hash, row.MagicEffect.OpenStartTick);
            Add(ref hash, row.MagicEffect.ContinueTime);
            Add(ref hash, row.MagicEffect.CloseTick);
            Add(ref hash, row.MagicEffect.RunStartTick);
            Add(ref hash, row.MagicEffect.RunInterval);
            Add(ref hash, row.MagicEffect.OwnerObjectId);
            Add(ref hash, row.MagicEffect.Flags);
        }
    }

    private bool ApplyUpsert(in HighVolumeEntityProjection projection)
    {
        if (projection.Key.ExternalObjectId <= 0 || projection.SpatialLayer == SpatialLayer.None)
        {
            return false;
        }

        if (_externalEntities.TryGetValue(projection.Key, out EntityId existing) && _registry.IsAlive(existing))
        {
            Entity storage = _entitiesByIndex[existing.Index];
            if (!_spatialIndex.TryUpdate(existing, projection.Transform.MapId, projection.Transform.X,
                    projection.Transform.Y, projection.SpatialLayer))
            {
                return false;
            }

            storage.Set(projection.Transform);
            SetKindComponent(storage, projection);
            _projectionsByIndex[existing.Index] = projection;
            return true;
        }

        EntityId entity = _registry.Create();
        EnsureEntityCapacity(entity.Index + 1);
        Entity created = _world.CreateEntity();
        created.Set(new HighVolumeIdentityComponent
        {
            Entity = entity,
            Kind = projection.Key.Kind,
            ExternalObjectId = projection.Key.ExternalObjectId
        });
        created.Set(projection.Transform);
        SetKindComponent(created, projection);
        created.Set<ActiveHighVolumeEntityTag>();
        _entitiesByIndex[entity.Index] = created;
        _projectionsByIndex[entity.Index] = projection;
        _externalEntities[projection.Key] = entity;
        if (_spatialIndex.TryAdd(new SpatialEntry(entity, projection.Key.ExternalObjectId,
                projection.Transform.MapId, projection.Transform.X, projection.Transform.Y, projection.SpatialLayer)))
        {
            return true;
        }

        _externalEntities.Remove(projection.Key);
        _entitiesByIndex[entity.Index] = default;
        _projectionsByIndex[entity.Index] = default;
        created.Dispose();
        _registry.Destroy(entity);
        return false;
    }

    private bool ApplyDestroy(HighVolumeEntityKey key)
    {
        if (!_externalEntities.TryGetValue(key, out EntityId entity) || !_registry.IsAlive(entity))
        {
            return false;
        }

        if (!_spatialIndex.TryRemove(entity)) return false;
        Entity storage = _entitiesByIndex[entity.Index];
        storage.Dispose();
        _entitiesByIndex[entity.Index] = default;
        _projectionsByIndex[entity.Index] = default;
        _externalEntities.Remove(key);
        return _registry.Destroy(entity);
    }

    private static void SetKindComponent(Entity storage, in HighVolumeEntityProjection projection)
    {
        if (projection.Key.Kind == HighVolumeEntityKind.GroundItem)
        {
            storage.Set(projection.GroundItem);
        }
        else
        {
            storage.Set(projection.MagicEffect);
        }
    }

    private void EnsureEntityCapacity(int required)
    {
        if (required <= _entitiesByIndex.Length) return;
        var capacity = checked(_entitiesByIndex.Length * 2);
        while (capacity < required) capacity = checked(capacity * 2);
        Array.Resize(ref _entitiesByIndex, capacity);
        Array.Resize(ref _projectionsByIndex, capacity);
    }

    private void EnsureHashCapacity(int required)
    {
        if (required <= _hashRows.Length) return;
        var capacity = checked(_hashRows.Length * 2);
        while (capacity < required) capacity = checked(capacity * 2);
        Array.Resize(ref _hashRows, capacity);
    }

    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((ulong)(uint)value));

    private static void Add(ref ulong hash, uint value) => Add(ref hash, (ulong)value);

    private static void Add(ref ulong hash, ulong value)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}

internal readonly record struct HighVolumeHashRow(
    HighVolumeEntityKey Key,
    TransformComponent Transform,
    GroundItemComponent GroundItem,
    MagicEffectComponent MagicEffect);

internal static class HighVolumeHashRows
{
    public static void Sort(HighVolumeHashRow[] rows, int count)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if ((uint)count > (uint)rows.Length) throw new ArgumentOutOfRangeException(nameof(count));

        // Array.Sort<T>(..., IComparer<T>) creates transient framework objects on this hot path.
        // A deterministic in-place heap sort keeps hash validation allocation-free after warmup.
        for (var start = count / 2 - 1; start >= 0; start--)
        {
            SiftDown(rows, start, count);
        }

        for (var end = count - 1; end > 0; end--)
        {
            (rows[0], rows[end]) = (rows[end], rows[0]);
            SiftDown(rows, 0, end);
        }
    }

    private static void SiftDown(HighVolumeHashRow[] rows, int root, int count)
    {
        while (true)
        {
            int child = root * 2 + 1;
            if (child >= count) return;
            if (child + 1 < count && Compare(rows[child], rows[child + 1]) < 0) child++;
            if (Compare(rows[root], rows[child]) >= 0) return;
            (rows[root], rows[child]) = (rows[child], rows[root]);
            root = child;
        }
    }

    private static int Compare(in HighVolumeHashRow x, in HighVolumeHashRow y)
    {
        int kind = ((int)x.Key.Kind).CompareTo((int)y.Key.Kind);
        return kind != 0 ? kind : x.Key.ExternalObjectId.CompareTo(y.Key.ExternalObjectId);
    }
}
