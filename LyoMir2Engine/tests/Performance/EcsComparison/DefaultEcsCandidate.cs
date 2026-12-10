using DefaultEcs;

namespace Performance.EcsComparison;

public sealed class DefaultEcsCandidate : IMonsterEcsCandidate
{
    private World? _world;
    private EntitySet? _activeSet;
    private Entity[] _entities = [];

    public string Name => "DefaultEcs";

    public string Version => typeof(World).Assembly.GetName().Version?.ToString() ?? "unknown";

    public void Reset(IReadOnlyList<MonsterSeed> seeds)
    {
        DisposeWorld();
        _world = new World(seeds.Count);
        _entities = new Entity[seeds.Count];
        foreach (MonsterSeed seed in seeds)
        {
            Entity entity = _world.CreateEntity();
            MonsterIdentity identity = MonsterStateFactory.Identity(seed);
            MonsterPosition position = MonsterStateFactory.Position(seed);
            MonsterVitals vitals = MonsterStateFactory.Vitals(seed);
            MonsterAiState ai = MonsterStateFactory.Ai(seed);
            entity.Set(identity);
            entity.Set(position);
            entity.Set(vitals);
            entity.Set(ai);
            if (seed.Active)
            {
                entity.Set<CombatActive>();
            }

            _entities[seed.EntityId] = entity;
        }

        _activeSet = _world.GetEntities()
            .With<MonsterIdentity>()
            .With<MonsterPosition>()
            .With<MonsterVitals>()
            .With<MonsterAiState>()
            .With<CombatActive>()
            .AsSet();
    }

    public long SequentialUpdate(int iterations)
    {
        EntitySet activeSet = GetActiveSet();
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            foreach (Entity entity in activeSet.GetEntities())
            {
                ref MonsterPosition position = ref entity.Get<MonsterPosition>();
                ref MonsterVitals vitals = ref entity.Get<MonsterVitals>();
                ref MonsterAiState ai = ref entity.Get<MonsterAiState>();
                checksum += MonsterStateFactory.Update(ref position, ref vitals, ref ai);
            }
        }

        return checksum;
    }

    public long RandomAccess(ReadOnlySpan<int> entityIds)
    {
        long checksum = 0;
        foreach (int entityId in entityIds)
        {
            Entity entity = _entities[entityId];
            ref MonsterPosition position = ref entity.Get<MonsterPosition>();
            ref MonsterAiState ai = ref entity.Get<MonsterAiState>();
            checksum += MonsterStateFactory.RandomUpdate(ref position, ref ai, entityId);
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
                Entity entity = _entities[entityId];
                if (entity.Has<CombatActive>())
                {
                    entity.Remove<CombatActive>();
                    checksum -= entityId + 1L;
                }
                else
                {
                    entity.Set<CombatActive>();
                    checksum += entityId + 1L;
                }
            }
        }

        return checksum;
    }

    public long CachedQuery(int iterations)
    {
        EntitySet activeSet = GetActiveSet();
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            foreach (Entity entity in activeSet.GetEntities())
            {
                ref MonsterVitals vitals = ref entity.Get<MonsterVitals>();
                checksum += vitals.Health + vitals.Attack;
            }
        }

        return checksum;
    }

    public long ParallelUpdate(int iterations, int degreeOfParallelism)
    {
        ParallelOptions options = new() { MaxDegreeOfParallelism = degreeOfParallelism };
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            long iterationChecksum = 0;
            Parallel.For(0, _entities.Length, options,
                () => 0L,
                (index, _, local) =>
                {
                    Entity entity = _entities[index];
                    if (!entity.Has<CombatActive>())
                    {
                        return local;
                    }

                    ref MonsterPosition position = ref entity.Get<MonsterPosition>();
                    ref MonsterVitals vitals = ref entity.Get<MonsterVitals>();
                    ref MonsterAiState ai = ref entity.Get<MonsterAiState>();
                    return local + MonsterStateFactory.Update(ref position, ref vitals, ref ai);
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

        for (int entityId = 0; entityId < _entities.Length; entityId++)
        {
            Entity entity = _entities[entityId];
            destination[entityId] = new MonsterSnapshot(
                entityId,
                entity.Get<MonsterPosition>(),
                entity.Get<MonsterVitals>(),
                entity.Get<MonsterAiState>(),
                entity.Has<CombatActive>());
        }
    }

    public void Dispose() => DisposeWorld();

    private EntitySet GetActiveSet() => _activeSet ?? throw new InvalidOperationException("候选尚未初始化。");

    private void DisposeWorld()
    {
        _activeSet?.Dispose();
        _activeSet = null;
        _world?.Dispose();
        _world = null;
    }
}