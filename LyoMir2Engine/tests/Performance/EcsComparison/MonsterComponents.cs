namespace Performance.EcsComparison;

public readonly record struct MonsterSeed(
    int EntityId,
    int MapId,
    int TemplateId,
    int SpawnX,
    int SpawnY,
    int Range,
    int RespawnMinutes,
    int Priority,
    bool Active);

public struct MonsterIdentity
{
    public int EntityId;
    public int MapId;
    public int TemplateId;
    public int SpawnSequence;
}

public struct MonsterPosition
{
    public int X;
    public int Y;
    public int SpawnX;
    public int SpawnY;
}

public struct MonsterVitals
{
    public int Health;
    public int MaxHealth;
    public int Attack;
    public int Defense;
    public int MagicDefense;
    public int Accuracy;
    public int Agility;
    public int Level;
}

public struct MonsterAiState
{
    public int TargetEntityId;
    public int NextThinkTick;
    public int NextMoveTick;
    public int NextAttackTick;
    public int HomeRange;
    public int Flags;
    public long LastDamageTick;
    public long RandomState;
}

public readonly struct CombatActive;

public readonly record struct MonsterSnapshot(
    int EntityId,
    MonsterPosition Position,
    MonsterVitals Vitals,
    MonsterAiState Ai,
    bool Active);