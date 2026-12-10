using DefaultEcs;

namespace GameSvr.Simulation;

public enum ProjectileExecutionPhase : byte
{
    Human = 1,
    Monster = 2
}

public readonly record struct ProjectileSpawn(
    uint Sequence,
    EntityId Caster,
    int CasterObjectId,
    EntityId Target,
    int TargetObjectId,
    int MapId,
    int StartX,
    int StartY,
    int TargetX,
    int TargetY,
    int SpawnTick,
    int DueTick,
    int DurationMilliseconds,
    int Range,
    int Power,
    int ScriptMagicId,
    ProjectileExecutionPhase Phase);

public struct ProjectileIdentityComponent
{
    public EntityId Entity;
    public uint Sequence;
}

public struct ProjectileComponent
{
    public EntityId Caster;
    public int CasterObjectId;
    public EntityId Target;
    public int TargetObjectId;
    public int MapId;
    public int StartX;
    public int StartY;
    public int TargetX;
    public int TargetY;
    public int SpawnTick;
    public int DueTick;
    public int DurationMilliseconds;
    public int Range;
    public int Power;
    public int ScriptMagicId;
    public ProjectileExecutionPhase Phase;
}

public readonly struct ActiveProjectileTag;

public readonly record struct ProjectileSnapshot(
    ProjectileIdentityComponent Identity,
    TransformComponent Transform,
    ProjectileComponent Projectile);

public readonly record struct ProjectileImpact(
    EntityId Projectile,
    uint Sequence,
    EntityId Caster,
    int CasterObjectId,
    EntityId Target,
    int TargetObjectId,
    int TargetX,
    int TargetY,
    int Range,
    int Power,
    int ScriptMagicId,
    ProjectileExecutionPhase Phase);

public readonly record struct ProjectileAdvanceResult(
    int Scanned,
    int Moved,
    int Expired,
    bool OutputTruncated);

/// <summary>
/// Fixed-capacity projectile ECS. The entity set is scanned by phase; impacts are emitted in spawn-sequence order.
/// </summary>
public sealed class DefaultEcsProjectileWorld : IDisposable
{
    private readonly World _world;
    private readonly EntityRegistry _registry;
    private readonly EntitySet _activeProjectiles;
    private readonly ProjectileChunkedSoaStore _states;
    private readonly UniformGridSpatialIndex _spatialIndex;
    private readonly Entity[] _entitiesByIndex;
    private readonly ProjectileHashRow[] _hashRows;
    private bool _disposed;

    public DefaultEcsProjectileWorld(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        _world = new World(capacity);
        _registry = new EntityRegistry(capacity);
        _states = new ProjectileChunkedSoaStore(capacity);
        _spatialIndex = new UniformGridSpatialIndex(capacity);
        _entitiesByIndex = new Entity[capacity];
        _hashRows = new ProjectileHashRow[capacity];
        _activeProjectiles = _world.GetEntities()
            .With<ActiveProjectileTag>()
            .AsSet();
    }

    public int Capacity { get; }

    public int AliveCount => _registry.AliveCount;

    public ChunkedSoaLayout Layout => _states.Layout;

    public ISpatialIndex SpatialIndex => _spatialIndex;

    public bool TrySpawn(in ProjectileSpawn spawn, out EntityId projectile)
    {
        ThrowIfDisposed();
        projectile = default;
        if (AliveCount >= Capacity || !IsValid(spawn)) return false;

        EntityId entity = _registry.Create();
        if ((uint)entity.Index >= (uint)_entitiesByIndex.Length)
        {
            _registry.Destroy(entity);
            return false;
        }

        Entity storage = _world.CreateEntity();
        storage.Set<ActiveProjectileTag>();
        _entitiesByIndex[entity.Index] = storage;
        if (!_states.TryAdd(entity, spawn) ||
            !_spatialIndex.TryAdd(new SpatialEntry(
                entity, entity.Index + 1, spawn.MapId, spawn.StartX, spawn.StartY, SpatialLayer.Projectile)))
        {
            _states.Remove(entity);
            _entitiesByIndex[entity.Index] = default;
            storage.Dispose();
            _registry.Destroy(entity);
            return false;
        }

        projectile = entity;
        return true;
    }

    public bool TryGetSnapshot(EntityId projectile, out ProjectileSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (!_registry.IsAlive(projectile))
        {
            snapshot = default;
            return false;
        }
        return _states.TryGetSnapshot(projectile, out snapshot);
    }

    public ProjectileAdvanceResult Advance(
        ProjectileExecutionPhase phase,
        int currentTick,
        Span<ProjectileImpact> impacts)
    {
        ThrowIfDisposed();
        if (phase is not (ProjectileExecutionPhase.Human or ProjectileExecutionPhase.Monster))
        {
            throw new ArgumentOutOfRangeException(nameof(phase));
        }

        int scanned = 0;
        int moved = 0;
        int expired = 0;
        bool truncated = false;
        ChunkedSoaLayout layout = _states.Layout;
        for (var chunkIndex = 0; chunkIndex < layout.ActiveChunks; chunkIndex++)
        {
            ProjectileSoaChunk chunk = _states.GetActiveChunk(chunkIndex);
            Span<ProjectileIdentityComponent> identities = chunk.Identities;
            Span<TransformComponent> transforms = chunk.Transforms;
            Span<ProjectileComponent> projectiles = chunk.Projectiles;
            for (var offset = 0; offset < chunk.Length; offset++)
            {
                ref ProjectileComponent state = ref projectiles[offset];
                if (state.Phase != phase) continue;
                scanned++;
                ref ProjectileIdentityComponent identity = ref identities[offset];
                if (HasReached(currentTick, state.DueTick))
                {
                    if (expired >= impacts.Length)
                    {
                        truncated = true;
                        continue;
                    }
                    impacts[expired++] = new ProjectileImpact(
                        identity.Entity,
                        identity.Sequence,
                        state.Caster,
                        state.CasterObjectId,
                        state.Target,
                        state.TargetObjectId,
                        state.TargetX,
                        state.TargetY,
                        state.Range,
                        state.Power,
                        state.ScriptMagicId,
                        state.Phase);
                    continue;
                }

                int elapsed = Math.Clamp(unchecked(currentTick - state.SpawnTick), 0, state.DurationMilliseconds);
                int x = Interpolate(state.StartX, state.TargetX, elapsed, state.DurationMilliseconds);
                int y = Interpolate(state.StartY, state.TargetY, elapsed, state.DurationMilliseconds);
                ref TransformComponent transform = ref transforms[offset];
                if (transform.X == x && transform.Y == y) continue;
                transform.X = x;
                transform.Y = y;
                if (!_spatialIndex.TryUpdate(identity.Entity, state.MapId, x, y, SpatialLayer.Projectile))
                {
                    throw new InvalidOperationException("Projectile spatial index diverged from ECS state.");
                }
                moved++;
            }
        }

        SortImpacts(impacts[..expired]);
        for (var index = 0; index < expired; index++)
        {
            if (!Destroy(impacts[index].Projectile))
            {
                throw new InvalidOperationException("Expired projectile could not be destroyed.");
            }
        }
        return new ProjectileAdvanceResult(scanned, moved, expired, truncated);
    }

    public ulong ComputeStateHash()
    {
        ThrowIfDisposed();
        int count = 0;
        ChunkedSoaLayout layout = _states.Layout;
        for (var chunkIndex = 0; chunkIndex < layout.ActiveChunks; chunkIndex++)
        {
            ProjectileSoaChunk chunk = _states.GetActiveChunk(chunkIndex);
            for (var offset = 0; offset < chunk.Length; offset++)
            {
                _hashRows[count++] = new ProjectileHashRow(
                    chunk.Identities[offset],
                    chunk.Transforms[offset],
                    chunk.Projectiles[offset]);
            }
        }
        SortRows(_hashRows.AsSpan(0, count));
        ulong hash = 14695981039346656037UL;
        for (var index = 0; index < count; index++)
        {
            ref readonly ProjectileHashRow row = ref _hashRows[index];
            Add(ref hash, row.Identity.Entity.Index);
            Add(ref hash, row.Identity.Entity.Generation);
            Add(ref hash, row.Identity.Sequence);
            Add(ref hash, row.Transform.MapId);
            Add(ref hash, row.Transform.X);
            Add(ref hash, row.Transform.Y);
            Add(ref hash, row.Projectile.Caster.Index);
            Add(ref hash, row.Projectile.Caster.Generation);
            Add(ref hash, row.Projectile.CasterObjectId);
            Add(ref hash, row.Projectile.Target.Index);
            Add(ref hash, row.Projectile.Target.Generation);
            Add(ref hash, row.Projectile.TargetObjectId);
            Add(ref hash, row.Projectile.MapId);
            Add(ref hash, row.Projectile.StartX);
            Add(ref hash, row.Projectile.StartY);
            Add(ref hash, row.Projectile.TargetX);
            Add(ref hash, row.Projectile.TargetY);
            Add(ref hash, row.Projectile.SpawnTick);
            Add(ref hash, row.Projectile.DueTick);
            Add(ref hash, row.Projectile.DurationMilliseconds);
            Add(ref hash, row.Projectile.Range);
            Add(ref hash, row.Projectile.Power);
            Add(ref hash, row.Projectile.ScriptMagicId);
            Add(ref hash, (int)row.Projectile.Phase);
        }
        return hash;
    }

    public void Clear()
    {
        ThrowIfDisposed();
        while (_states.Count > 0)
        {
            Destroy(_states.GetEntityAt(_states.Count - 1));
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        Clear();
        _activeProjectiles.Dispose();
        _world.Dispose();
        _states.Dispose();
        _disposed = true;
    }

    private bool Destroy(EntityId projectile)
    {
        if (!_registry.IsAlive(projectile) || !_spatialIndex.TryRemove(projectile)) return false;
        Entity storage = _entitiesByIndex[projectile.Index];
        _entitiesByIndex[projectile.Index] = default;
        storage.Dispose();
        if (!_states.Remove(projectile))
        {
            throw new InvalidOperationException("Projectile SoA state diverged from entity registry.");
        }
        return _registry.Destroy(projectile);
    }

    private static bool IsValid(in ProjectileSpawn spawn) =>
        spawn.Sequence > 0 && spawn.Caster.IsValid && spawn.CasterObjectId > 0 &&
        spawn.Target.IsValid && spawn.TargetObjectId > 0 && spawn.MapId > 0 &&
        spawn.DurationMilliseconds > 0 && spawn.Range >= 0 && spawn.Power >= 0 &&
        spawn.Phase is ProjectileExecutionPhase.Human or ProjectileExecutionPhase.Monster;

    private static bool HasReached(int currentTick, int dueTick) => unchecked(currentTick - dueTick) >= 0;

    private static int Interpolate(int start, int end, int elapsed, int duration) =>
        start + (int)(((long)end - start) * elapsed / duration);

    private static void SortImpacts(Span<ProjectileImpact> impacts)
    {
        for (var start = impacts.Length / 2 - 1; start >= 0; start--) SiftDown(impacts, start, impacts.Length);
        for (var end = impacts.Length - 1; end > 0; end--)
        {
            (impacts[0], impacts[end]) = (impacts[end], impacts[0]);
            SiftDown(impacts, 0, end);
        }
    }

    private static void SiftDown(Span<ProjectileImpact> impacts, int root, int count)
    {
        while (true)
        {
            int child = root * 2 + 1;
            if (child >= count) return;
            if (child + 1 < count && Compare(impacts[child], impacts[child + 1]) < 0) child++;
            if (Compare(impacts[root], impacts[child]) >= 0) return;
            (impacts[root], impacts[child]) = (impacts[child], impacts[root]);
            root = child;
        }
    }

    private static int Compare(in ProjectileImpact left, in ProjectileImpact right)
    {
        int sequence = left.Sequence.CompareTo(right.Sequence);
        return sequence != 0 ? sequence : left.Projectile.Index.CompareTo(right.Projectile.Index);
    }

    private static void SortRows(Span<ProjectileHashRow> rows)
    {
        for (var start = rows.Length / 2 - 1; start >= 0; start--) SiftDown(rows, start, rows.Length);
        for (var end = rows.Length - 1; end > 0; end--)
        {
            (rows[0], rows[end]) = (rows[end], rows[0]);
            SiftDown(rows, 0, end);
        }
    }

    private static void SiftDown(Span<ProjectileHashRow> rows, int root, int count)
    {
        while (true)
        {
            int child = root * 2 + 1;
            if (child >= count) return;
            if (child + 1 < count && rows[child].Identity.Sequence < rows[child + 1].Identity.Sequence) child++;
            if (rows[root].Identity.Sequence >= rows[child].Identity.Sequence) return;
            (rows[root], rows[child]) = (rows[child], rows[root]);
            root = child;
        }
    }

    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((uint)value));

    private static void Add(ref ulong hash, uint value)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    private readonly record struct ProjectileHashRow(
        ProjectileIdentityComponent Identity,
        TransformComponent Transform,
        ProjectileComponent Projectile);
}
