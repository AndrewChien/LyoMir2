namespace Performance.EcsComparison;

public interface IMonsterEcsCandidate : IDisposable
{
    string Name { get; }

    string Version { get; }

    void Reset(IReadOnlyList<MonsterSeed> seeds);

    long SequentialUpdate(int iterations);

    long RandomAccess(ReadOnlySpan<int> entityIds);

    long StructuralChange(ReadOnlySpan<int> entityIds, int iterations);

    long CachedQuery(int iterations);

    long ParallelUpdate(int iterations, int degreeOfParallelism);

    void CopySnapshots(Span<MonsterSnapshot> destination);
}

internal static class MonsterStateFactory
{
    public static MonsterIdentity Identity(in MonsterSeed seed) => new()
    {
        EntityId = seed.EntityId,
        MapId = seed.MapId,
        TemplateId = seed.TemplateId,
        SpawnSequence = seed.EntityId
    };

    public static MonsterPosition Position(in MonsterSeed seed) => new()
    {
        X = seed.SpawnX,
        Y = seed.SpawnY,
        SpawnX = seed.SpawnX,
        SpawnY = seed.SpawnY
    };

    public static MonsterVitals Vitals(in MonsterSeed seed)
    {
        int level = 1 + Math.Abs(seed.TemplateId % 80);
        int maxHealth = 100 + level * 23;
        return new MonsterVitals
        {
            Health = maxHealth,
            MaxHealth = maxHealth,
            Attack = 8 + level * 3,
            Defense = 4 + level * 2,
            MagicDefense = 3 + level * 2,
            Accuracy = 10 + level,
            Agility = 8 + level / 2,
            Level = level
        };
    }

    public static MonsterAiState Ai(in MonsterSeed seed) => new()
    {
        TargetEntityId = -1,
        NextThinkTick = seed.EntityId & 7,
        NextMoveTick = seed.EntityId & 3,
        NextAttackTick = seed.EntityId & 15,
        HomeRange = seed.Range,
        Flags = seed.Priority,
        LastDamageTick = -1,
        RandomState = unchecked((long)(uint)seed.TemplateId << 32) | (uint)seed.EntityId
    };

    public static long Update(ref MonsterPosition position, ref MonsterVitals vitals, ref MonsterAiState ai)
    {
        uint random = unchecked((uint)ai.RandomState * 1_664_525u + 1_013_904_223u);
        ai.RandomState = random;
        position.X += (int)(random % 3) - 1;
        position.Y += (int)((random >> 8) % 3) - 1;
        ai.NextThinkTick += 4;
        ai.NextMoveTick += 2;
        ai.NextAttackTick += 7;
        int damage = (int)((random >> 16) & 3);
        vitals.Health = vitals.Health > damage ? vitals.Health - damage : vitals.MaxHealth;
        return position.X + position.Y + vitals.Health + ai.NextThinkTick;
    }

    public static long RandomUpdate(ref MonsterPosition position, ref MonsterAiState ai, int entityId)
    {
        position.X += (entityId & 1) == 0 ? 1 : -1;
        ai.TargetEntityId = entityId;
        return position.X + ai.TargetEntityId;
    }
}