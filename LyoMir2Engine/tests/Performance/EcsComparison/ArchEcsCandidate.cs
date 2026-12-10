using Arch.Core;

namespace Performance.EcsComparison;

public sealed class ArchEcsCandidate : IMonsterEcsCandidate
{
    private World? _world;
    private Entity[] _entities = [];
    private readonly QueryDescription _activeQuery = new QueryDescription()
        .WithAll<MonsterIdentity, MonsterPosition, MonsterVitals, MonsterAiState, CombatActive>();

    public string Name => "Arch";

    public string Version => typeof(World).Assembly.GetName().Version?.ToString() ?? "unknown";

    public void Reset(IReadOnlyList<MonsterSeed> seeds)
    {
        DisposeWorld();
        _world = World.Create();
        _entities = new Entity[seeds.Count];
        foreach (MonsterSeed seed in seeds)
        {
            MonsterIdentity identity = MonsterStateFactory.Identity(seed);
            MonsterPosition position = MonsterStateFactory.Position(seed);
            MonsterVitals vitals = MonsterStateFactory.Vitals(seed);
            MonsterAiState ai = MonsterStateFactory.Ai(seed);
            _entities[seed.EntityId] = seed.Active
                ? _world.Create(identity, position, vitals, ai, new CombatActive())
                : _world.Create(identity, position, vitals, ai);
        }
    }

    public long SequentialUpdate(int iterations)
    {
        World world = GetWorld();
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            world.Query(in _activeQuery,
                (ref MonsterPosition position, ref MonsterVitals vitals, ref MonsterAiState ai) =>
                {
                    checksum += MonsterStateFactory.Update(ref position, ref vitals, ref ai);
                });
        }

        return checksum;
    }

    public long RandomAccess(ReadOnlySpan<int> entityIds)
    {
        World world = GetWorld();
        long checksum = 0;
        foreach (int entityId in entityIds)
        {
            Entity entity = _entities[entityId];
            ref MonsterPosition position = ref world.Get<MonsterPosition>(entity);
            ref MonsterAiState ai = ref world.Get<MonsterAiState>(entity);
            checksum += MonsterStateFactory.RandomUpdate(ref position, ref ai, entityId);
        }

        return checksum;
    }

    public long StructuralChange(ReadOnlySpan<int> entityIds, int iterations)
    {
        World world = GetWorld();
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            foreach (int entityId in entityIds)
            {
                Entity entity = _entities[entityId];
                if (world.Has<CombatActive>(entity))
                {
                    world.Remove<CombatActive>(entity);
                    checksum -= entityId + 1L;
                }
                else
                {
                    world.Add<CombatActive>(entity);
                    checksum += entityId + 1L;
                }
            }
        }

        return checksum;
    }

    public long CachedQuery(int iterations)
    {
        World world = GetWorld();
        long checksum = 0;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            world.Query(in _activeQuery, (ref MonsterVitals vitals) =>
            {
                checksum += vitals.Health + vitals.Attack;
            });
        }

        return checksum;
    }

    public long ParallelUpdate(int iterations, int degreeOfParallelism)
    {
        World world = GetWorld();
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
                    if (!world.Has<CombatActive>(entity))
                    {
                        return local;
                    }

                    ref MonsterPosition position = ref world.Get<MonsterPosition>(entity);
                    ref MonsterVitals vitals = ref world.Get<MonsterVitals>(entity);
                    ref MonsterAiState ai = ref world.Get<MonsterAiState>(entity);
                    return local + MonsterStateFactory.Update(ref position, ref vitals, ref ai);
                },
                local => Interlocked.Add(ref iterationChecksum, local));
            checksum += iterationChecksum;
        }

        return checksum;
    }

    public void CopySnapshots(Span<MonsterSnapshot> destination)
    {
        World world = GetWorld();
        if (destination.Length < _entities.Length)
        {
            throw new ArgumentException("目标快照空间不足。", nameof(destination));
        }

        for (int entityId = 0; entityId < _entities.Length; entityId++)
        {
            Entity entity = _entities[entityId];
            destination[entityId] = new MonsterSnapshot(
                entityId,
                world.Get<MonsterPosition>(entity),
                world.Get<MonsterVitals>(entity),
                world.Get<MonsterAiState>(entity),
                world.Has<CombatActive>(entity));
        }
    }

    public void Dispose() => DisposeWorld();

    private World GetWorld() => _world ?? throw new InvalidOperationException("候选尚未初始化。");

    private void DisposeWorld()
    {
        if (_world is not null)
        {
            World.Destroy(_world);
            _world = null;
        }
    }
}