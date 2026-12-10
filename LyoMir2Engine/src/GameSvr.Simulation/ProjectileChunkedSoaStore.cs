using System.Buffers;
using System.Runtime.CompilerServices;

namespace GameSvr.Simulation;

public readonly record struct ChunkedSoaLayout(
    int Count,
    int Capacity,
    int ChunkCapacity,
    int AllocatedChunks,
    int ActiveChunks,
    int ComponentColumns,
    bool UsesArrayPool);

internal sealed class ProjectileChunkedSoaStore : IDisposable
{
    internal const int SlotsPerChunk = 512;
    private readonly Chunk[] _chunks;
    private readonly int[] _slotByEntityIndex;
    private readonly int _capacity;
    private bool _disposed;

    public ProjectileChunkedSoaStore(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
        _slotByEntityIndex = new int[capacity];
        Array.Fill(_slotByEntityIndex, -1);
        _chunks = new Chunk[(capacity + SlotsPerChunk - 1) / SlotsPerChunk];
        var initialized = 0;
        try
        {
            for (; initialized < _chunks.Length; initialized++)
            {
                _chunks[initialized] = new Chunk();
            }
        }
        catch
        {
            for (var index = 0; index < initialized; index++)
            {
                _chunks[index].Return();
            }
            throw;
        }
    }

    public int Count { get; private set; }

    public ChunkedSoaLayout Layout => new(
        Count,
        _capacity,
        SlotsPerChunk,
        _chunks.Length,
        (Count + SlotsPerChunk - 1) / SlotsPerChunk,
        ComponentColumns: 3,
        UsesArrayPool: true);

    public bool TryAdd(EntityId entity, in ProjectileSpawn spawn)
    {
        ThrowIfDisposed();
        if (Count >= _capacity ||
            (uint)entity.Index >= (uint)_slotByEntityIndex.Length ||
            _slotByEntityIndex[entity.Index] >= 0)
        {
            return false;
        }

        int slot = Count++;
        GetLocation(slot, out Chunk chunk, out int offset);
        chunk.Identities[offset] = new ProjectileIdentityComponent
        {
            Entity = entity,
            Sequence = spawn.Sequence
        };
        chunk.Transforms[offset] = new TransformComponent
        {
            MapId = spawn.MapId,
            X = spawn.StartX,
            Y = spawn.StartY
        };
        chunk.Projectiles[offset] = new ProjectileComponent
        {
            Caster = spawn.Caster,
            CasterObjectId = spawn.CasterObjectId,
            Target = spawn.Target,
            TargetObjectId = spawn.TargetObjectId,
            MapId = spawn.MapId,
            StartX = spawn.StartX,
            StartY = spawn.StartY,
            TargetX = spawn.TargetX,
            TargetY = spawn.TargetY,
            SpawnTick = spawn.SpawnTick,
            DueTick = spawn.DueTick,
            DurationMilliseconds = spawn.DurationMilliseconds,
            Range = spawn.Range,
            Power = spawn.Power,
            ScriptMagicId = spawn.ScriptMagicId,
            Phase = spawn.Phase
        };
        _slotByEntityIndex[entity.Index] = slot;
        return true;
    }

    public bool TryGetSnapshot(EntityId entity, out ProjectileSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (!TryGetSlot(entity, out int slot))
        {
            snapshot = default;
            return false;
        }

        GetLocation(slot, out Chunk chunk, out int offset);
        snapshot = new ProjectileSnapshot(
            chunk.Identities[offset],
            chunk.Transforms[offset],
            chunk.Projectiles[offset]);
        return true;
    }

    public EntityId GetEntityAt(int slot)
    {
        ThrowIfDisposed();
        if ((uint)slot >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(slot));
        GetLocation(slot, out Chunk chunk, out int offset);
        return chunk.Identities[offset].Entity;
    }

    public ProjectileSoaChunk GetActiveChunk(int chunkIndex)
    {
        ThrowIfDisposed();
        int activeChunks = (Count + SlotsPerChunk - 1) / SlotsPerChunk;
        if ((uint)chunkIndex >= (uint)activeChunks) throw new ArgumentOutOfRangeException(nameof(chunkIndex));
        int length = Math.Min(SlotsPerChunk, Count - chunkIndex * SlotsPerChunk);
        Chunk chunk = _chunks[chunkIndex];
        return new ProjectileSoaChunk(
            chunk.Identities.AsSpan(0, length),
            chunk.Transforms.AsSpan(0, length),
            chunk.Projectiles.AsSpan(0, length));
    }

    public bool Remove(EntityId entity)
    {
        ThrowIfDisposed();
        if (!TryGetSlot(entity, out int slot)) return false;

        int lastSlot = Count - 1;
        GetLocation(lastSlot, out Chunk lastChunk, out int lastOffset);
        if (slot != lastSlot)
        {
            GetLocation(slot, out Chunk destinationChunk, out int destinationOffset);
            destinationChunk.Identities[destinationOffset] = lastChunk.Identities[lastOffset];
            destinationChunk.Transforms[destinationOffset] = lastChunk.Transforms[lastOffset];
            destinationChunk.Projectiles[destinationOffset] = lastChunk.Projectiles[lastOffset];
            _slotByEntityIndex[destinationChunk.Identities[destinationOffset].Entity.Index] = slot;
        }

        lastChunk.Identities[lastOffset] = default;
        lastChunk.Transforms[lastOffset] = default;
        lastChunk.Projectiles[lastOffset] = default;
        _slotByEntityIndex[entity.Index] = -1;
        Count = lastSlot;
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        for (var index = 0; index < _chunks.Length; index++)
        {
            _chunks[index].Return();
        }
        Array.Fill(_slotByEntityIndex, -1);
        Count = 0;
        _disposed = true;
    }

    private bool TryGetSlot(EntityId entity, out int slot)
    {
        slot = -1;
        if (!entity.IsValid || (uint)entity.Index >= (uint)_slotByEntityIndex.Length) return false;
        int candidate = _slotByEntityIndex[entity.Index];
        if ((uint)candidate >= (uint)Count) return false;
        GetLocation(candidate, out Chunk chunk, out int offset);
        if (chunk.Identities[offset].Entity != entity) return false;
        slot = candidate;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void GetLocation(int slot, out Chunk chunk, out int offset)
    {
        chunk = _chunks[slot / SlotsPerChunk];
        offset = slot % SlotsPerChunk;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    private sealed class Chunk
    {
        public Chunk()
        {
            Identities = ArrayPool<ProjectileIdentityComponent>.Shared.Rent(SlotsPerChunk);
            Transforms = ArrayPool<TransformComponent>.Shared.Rent(SlotsPerChunk);
            Projectiles = ArrayPool<ProjectileComponent>.Shared.Rent(SlotsPerChunk);
        }

        public ProjectileIdentityComponent[] Identities { get; }

        public TransformComponent[] Transforms { get; }

        public ProjectileComponent[] Projectiles { get; }

        public void Return()
        {
            Array.Clear(Identities, 0, SlotsPerChunk);
            Array.Clear(Transforms, 0, SlotsPerChunk);
            Array.Clear(Projectiles, 0, SlotsPerChunk);
            ArrayPool<ProjectileIdentityComponent>.Shared.Return(Identities);
            ArrayPool<TransformComponent>.Shared.Return(Transforms);
            ArrayPool<ProjectileComponent>.Shared.Return(Projectiles);
        }
    }
}

internal readonly ref struct ProjectileSoaChunk
{
    public ProjectileSoaChunk(
        Span<ProjectileIdentityComponent> identities,
        Span<TransformComponent> transforms,
        Span<ProjectileComponent> projectiles)
    {
        Identities = identities;
        Transforms = transforms;
        Projectiles = projectiles;
    }

    public Span<ProjectileIdentityComponent> Identities { get; }

    public Span<TransformComponent> Transforms { get; }

    public Span<ProjectileComponent> Projectiles { get; }

    public int Length => Identities.Length;
}
