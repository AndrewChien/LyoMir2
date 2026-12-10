namespace Performance.EcsComparison;

public sealed class ChunkEcsCandidate : IMonsterEcsCandidate
{
    private const int ChunkCapacity = 512;
    private const int InactiveMask = int.MinValue;
    private DenseStore _active = new();
    private DenseStore _inactive = new();
    private int[] _locations = [];

    public string Name => "自研最小 Archetype/Chunk";

    public string Version => "poc-2";

    public void Reset(IReadOnlyList<MonsterSeed> seeds)
    {
        ChunkPool chunkPool = new();
        _active = new DenseStore(chunkPool);
        _inactive = new DenseStore(chunkPool);
        _locations = new int[seeds.Count];
        foreach (MonsterSeed seed in seeds)
        {
            DenseStore store = seed.Active ? _active : _inactive;
            int slot = store.Add(
                MonsterStateFactory.Identity(seed),
                MonsterStateFactory.Position(seed),
                MonsterStateFactory.Vitals(seed),
                MonsterStateFactory.Ai(seed));
            _locations[seed.EntityId] = EncodeLocation(seed.Active, slot);
        }

        chunkPool.PrimeStructuralSpare();
    }

    public long SequentialUpdate(int iterations)
    {
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            for (int chunkIndex = 0; chunkIndex < _active.ChunkCount; chunkIndex++)
            {
                checksum += _active.UpdateChunk(chunkIndex);
            }
        }

        return checksum;
    }

    public long RandomAccess(ReadOnlySpan<int> entityIds)
    {
        long checksum = 0;
        foreach (int entityId in entityIds)
        {
            int location = _locations[entityId];
            DenseStore store = IsActive(location) ? _active : _inactive;
            checksum += store.RandomUpdate(SlotOf(location), entityId);
        }

        return checksum;
    }

    public long StructuralChange(ReadOnlySpan<int> entityIds, int iterations)
    {
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            foreach (int entityId in entityIds)
            {
                ref int location = ref _locations[entityId];
                bool active = IsActive(location);
                int sourceSlot = SlotOf(location);
                DenseStore source = active ? _active : _inactive;
                DenseStore target = active ? _inactive : _active;
                source.Read(sourceSlot, out MonsterIdentity identity, out MonsterPosition position,
                    out MonsterVitals vitals, out MonsterAiState ai);
                int movedEntityId = source.RemoveAtSwapBack(sourceSlot);
                if (movedEntityId >= 0)
                {
                    _locations[movedEntityId] = EncodeLocation(active, sourceSlot);
                }

                bool targetActive = !active;
                location = EncodeLocation(targetActive, target.Add(identity, position, vitals, ai));
                checksum += targetActive ? entityId + 1L : -entityId - 1L;
            }
        }

        return checksum;
    }

    public long CachedQuery(int iterations)
    {
        DenseStore query = _active;
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            for (int chunkIndex = 0; chunkIndex < query.ChunkCount; chunkIndex++)
            {
                checksum += query.QueryChunk(chunkIndex);
            }
        }

        return checksum;
    }

    public long ParallelUpdate(int iterations, int degreeOfParallelism)
    {
        long checksum = 0;
        ParallelOptions options = new() { MaxDegreeOfParallelism = degreeOfParallelism };
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            long iterationChecksum = 0;
            Parallel.For(0, _active.ChunkCount, options,
                () => 0L,
                (chunkIndex, _, local) =>
                {
                    return local + _active.UpdateChunk(chunkIndex);
                },
                local => Interlocked.Add(ref iterationChecksum, local));
            checksum += iterationChecksum;
        }

        return checksum;
    }

    public void CopySnapshots(Span<MonsterSnapshot> destination)
    {
        if (destination.Length < _locations.Length)
        {
            throw new ArgumentException("目标快照空间不足。", nameof(destination));
        }

        for (int entityId = 0; entityId < _locations.Length; entityId++)
        {
            int location = _locations[entityId];
            int slot = SlotOf(location);
            bool active = IsActive(location);
            DenseStore store = active ? _active : _inactive;
            destination[entityId] = new MonsterSnapshot(
                entityId,
                store.Position(slot),
                store.Vitals(slot),
                store.Ai(slot),
                active);
        }
    }

    public void Dispose()
    {
    }

    private static int EncodeLocation(bool active, int slot) => active ? slot : slot | InactiveMask;

    private static bool IsActive(int location) => location >= 0;

    private static int SlotOf(int location) => location & int.MaxValue;

    private sealed class DenseStore
    {
        private readonly ChunkPool _chunkPool;
        private readonly List<Chunk> _chunks = [];

        public DenseStore(ChunkPool? chunkPool = null)
        {
            _chunkPool = chunkPool ?? new ChunkPool();
        }

        public int Count { get; private set; }

        public int ChunkCount => (Count + ChunkCapacity - 1) / ChunkCapacity;

        public int Add(MonsterIdentity identity, MonsterPosition position, MonsterVitals vitals, MonsterAiState ai)
        {
            int slot = Count++;
            Chunk chunk = EnsureChunk(slot / ChunkCapacity);
            int offset = slot % ChunkCapacity;
            chunk.Identities[offset] = identity;
            chunk.Positions[offset] = position;
            chunk.Vitals[offset] = vitals;
            chunk.Ai[offset] = ai;
            return slot;
        }

        public int RemoveAtSwapBack(int slot)
        {
            int lastSlot = --Count;
            if (slot == lastSlot)
            {
                ReleaseUnusedLastChunk();
                return -1;
            }

            Read(lastSlot, out MonsterIdentity identity, out MonsterPosition position,
                out MonsterVitals vitals, out MonsterAiState ai);
            Chunk target = _chunks[slot / ChunkCapacity];
            int offset = slot % ChunkCapacity;
            target.Identities[offset] = identity;
            target.Positions[offset] = position;
            target.Vitals[offset] = vitals;
            target.Ai[offset] = ai;
            ReleaseUnusedLastChunk();
            return identity.EntityId;
        }

        public void Read(int slot, out MonsterIdentity identity, out MonsterPosition position,
            out MonsterVitals vitals, out MonsterAiState ai)
        {
            Chunk chunk = _chunks[slot / ChunkCapacity];
            int offset = slot % ChunkCapacity;
            identity = chunk.Identities[offset];
            position = chunk.Positions[offset];
            vitals = chunk.Vitals[offset];
            ai = chunk.Ai[offset];
        }

        public long UpdateChunk(int chunkIndex)
        {
            Chunk chunk = _chunks[chunkIndex];
            MonsterPosition[] positions = chunk.Positions;
            MonsterVitals[] vitals = chunk.Vitals;
            MonsterAiState[] ai = chunk.Ai;
            int length = Math.Min(ChunkCapacity, Count - chunkIndex * ChunkCapacity);
            long checksum = 0;
            for (int offset = 0; offset < length; offset++)
            {
                checksum += MonsterStateFactory.Update(ref positions[offset], ref vitals[offset], ref ai[offset]);
            }

            return checksum;
        }

        public long RandomUpdate(int slot, int entityId)
        {
            Chunk chunk = _chunks[slot / ChunkCapacity];
            int offset = slot % ChunkCapacity;
            return MonsterStateFactory.RandomUpdate(ref chunk.Positions[offset], ref chunk.Ai[offset], entityId);
        }

        public long QueryChunk(int chunkIndex)
        {
            MonsterVitals[] vitals = _chunks[chunkIndex].Vitals;
            int length = Math.Min(ChunkCapacity, Count - chunkIndex * ChunkCapacity);
            long checksum = 0;
            for (int offset = 0; offset < length; offset++)
            {
                checksum += vitals[offset].Health + vitals[offset].Attack;
            }

            return checksum;
        }

        public ref MonsterPosition Position(int slot) => ref _chunks[slot / ChunkCapacity].Positions[slot % ChunkCapacity];

        public ref MonsterVitals Vitals(int slot) => ref _chunks[slot / ChunkCapacity].Vitals[slot % ChunkCapacity];

        public ref MonsterAiState Ai(int slot) => ref _chunks[slot / ChunkCapacity].Ai[slot % ChunkCapacity];

        private Chunk EnsureChunk(int index)
        {
            while (_chunks.Count <= index)
            {
                _chunks.Add(_chunkPool.Rent());
            }

            return _chunks[index];
        }

        private void ReleaseUnusedLastChunk()
        {
            if ((Count & (ChunkCapacity - 1)) != 0 || _chunks.Count == 0)
            {
                return;
            }

            int lastIndex = _chunks.Count - 1;
            Chunk chunk = _chunks[lastIndex];
            _chunks.RemoveAt(lastIndex);
            _chunkPool.Return(chunk);
        }
    }

    private sealed class ChunkPool
    {
        private readonly Stack<Chunk> _spares = new(2);

        public Chunk Rent() => _spares.TryPop(out Chunk? chunk) ? chunk : new Chunk();

        public void Return(Chunk chunk) => _spares.Push(chunk);

        public void PrimeStructuralSpare()
        {
            if (_spares.Count == 0)
            {
                _spares.Push(new Chunk());
            }
        }
    }

    private sealed class Chunk
    {
        public MonsterIdentity[] Identities { get; } = new MonsterIdentity[ChunkCapacity];
        public MonsterPosition[] Positions { get; } = new MonsterPosition[ChunkCapacity];
        public MonsterVitals[] Vitals { get; } = new MonsterVitals[ChunkCapacity];
        public MonsterAiState[] Ai { get; } = new MonsterAiState[ChunkCapacity];
    }
}
