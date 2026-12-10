namespace Performance.EcsComparison;

/// <summary>
/// Conservative legacy baseline: one mutable reference object per monster while keeping the same hot fields and algorithms.
/// </summary>
public sealed class LegacyMonsterObjectCandidate : IMonsterEcsCandidate
{
    private LegacyMonsterObject[] _entities = [];
    private readonly List<LegacyMonsterObject> _active = [];
    private readonly List<LegacyMonsterObject> _inactive = [];

    public string Name => "旧式可变对象基线";

    public string Version => "reference-object-1";

    public void Reset(IReadOnlyList<MonsterSeed> seeds)
    {
        _entities = new LegacyMonsterObject[seeds.Count];
        _active.Clear();
        _inactive.Clear();
        foreach (MonsterSeed seed in seeds)
        {
            LegacyMonsterObject monster = new()
            {
                Identity = MonsterStateFactory.Identity(seed),
                Position = MonsterStateFactory.Position(seed),
                Vitals = MonsterStateFactory.Vitals(seed),
                Ai = MonsterStateFactory.Ai(seed),
                Active = seed.Active
            };
            List<LegacyMonsterObject> store = seed.Active ? _active : _inactive;
            monster.Slot = store.Count;
            store.Add(monster);
            _entities[seed.EntityId] = monster;
        }
    }

    public long SequentialUpdate(int iterations)
    {
        long checksum = 0;
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            foreach (LegacyMonsterObject monster in _active)
            {
                checksum += MonsterStateFactory.Update(ref monster.Position, ref monster.Vitals, ref monster.Ai);
            }
        }
        return checksum;
    }

    public long RandomAccess(ReadOnlySpan<int> entityIds)
    {
        long checksum = 0;
        foreach (int entityId in entityIds)
        {
            LegacyMonsterObject monster = _entities[entityId];
            checksum += MonsterStateFactory.RandomUpdate(ref monster.Position, ref monster.Ai, entityId);
        }
        return checksum;
    }

    public long StructuralChange(ReadOnlySpan<int> entityIds, int iterations)
    {
        long checksum = 0;
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            foreach (int entityId in entityIds)
            {
                LegacyMonsterObject monster = _entities[entityId];
                List<LegacyMonsterObject> source = monster.Active ? _active : _inactive;
                List<LegacyMonsterObject> target = monster.Active ? _inactive : _active;
                RemoveAtSwapBack(source, monster.Slot);
                monster.Active = !monster.Active;
                monster.Slot = target.Count;
                target.Add(monster);
                checksum += monster.Active ? entityId + 1L : -entityId - 1L;
            }
        }
        return checksum;
    }

    public long CachedQuery(int iterations)
    {
        List<LegacyMonsterObject> query = _active;
        long checksum = 0;
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            foreach (LegacyMonsterObject monster in query)
            {
                checksum += monster.Vitals.Health + monster.Vitals.Attack;
            }
        }
        return checksum;
    }

    public long ParallelUpdate(int iterations, int degreeOfParallelism)
    {
        long checksum = 0;
        ParallelOptions options = new() { MaxDegreeOfParallelism = degreeOfParallelism };
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            long iterationChecksum = 0;
            Parallel.For(0, _active.Count, options,
                () => 0L,
                (index, _, local) =>
                {
                    LegacyMonsterObject monster = _active[index];
                    return local + MonsterStateFactory.Update(ref monster.Position, ref monster.Vitals, ref monster.Ai);
                },
                local => Interlocked.Add(ref iterationChecksum, local));
            checksum += iterationChecksum;
        }
        return checksum;
    }

    public void CopySnapshots(Span<MonsterSnapshot> destination)
    {
        if (destination.Length < _entities.Length)
        {
            throw new ArgumentException("目标快照空间不足。", nameof(destination));
        }

        foreach (LegacyMonsterObject monster in _entities)
        {
            destination[monster.Identity.EntityId] = new MonsterSnapshot(
                monster.Identity.EntityId,
                monster.Position,
                monster.Vitals,
                monster.Ai,
                monster.Active);
        }
    }

    public void Dispose()
    {
    }

    private static void RemoveAtSwapBack(List<LegacyMonsterObject> store, int slot)
    {
        int last = store.Count - 1;
        if (slot != last)
        {
            LegacyMonsterObject moved = store[last];
            store[slot] = moved;
            moved.Slot = slot;
        }
        store.RemoveAt(last);
    }

    private sealed class LegacyMonsterObject
    {
        public MonsterIdentity Identity;
        public MonsterPosition Position;
        public MonsterVitals Vitals;
        public MonsterAiState Ai;
        public bool Active;
        public int Slot;
    }
}