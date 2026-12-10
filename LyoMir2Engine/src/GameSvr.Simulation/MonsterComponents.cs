namespace GameSvr.Simulation;

public struct MonsterIdentityComponent
{
    public EntityId Entity;
    public int ExternalObjectId;
    public int TemplateId;
}

public struct TransformComponent
{
    public int MapId;
    public int X;
    public int Y;
    public byte Direction;
}

public struct MovementComponent
{
    public int DestinationX;
    public int DestinationY;
    public int Speed;
    public int NextMoveTick;
}

public struct HealthComponent
{
    public int Current;
    public int Maximum;
}

public struct CombatComponent
{
    public int Attack;
    public int Defense;
    public int MagicDefense;
    public int Accuracy;
    public int Agility;
}

public struct TargetComponent
{
    public EntityId Target;
    public int ExternalObjectId;
}

public struct MonsterAiStateComponent
{
    public int NextThinkTick;
    public int ThinkInterval;
    public int Flags;
    public uint RandomState;
}

public struct CooldownComponent
{
    public const byte AttackReadyMask = 1;
    public const byte SkillReadyMask = 2;

    public int AttackRemainingMilliseconds;
    public int SkillRemainingMilliseconds;
    public byte ReadyFlags;
}

public struct SpawnLinkComponent
{
    public int SpawnDefinitionId;
    public int HomeX;
    public int HomeY;
    public int HomeRange;
}

public struct SummonLinkComponent
{
    public const byte HideMasterNameMask = 1;
    public const byte NoLevelUpMask = 2;
    public const byte RelaxedMask = 4;

    public int MasterExternalObjectId;
    public int RoyaltyTick;
    public int MasterTick;
    public int KillCount;
    public byte ExperienceLevel;
    public byte MakeLevel;
    public byte AttackMode;
    public byte Flags;
}

public struct MonsterStatusComponent
{
    public uint Flags;
}

public readonly struct ActiveMonsterTag;

public readonly record struct MonsterSpawn(
    int ExternalObjectId,
    int TemplateId,
    TransformComponent Transform,
    MovementComponent Movement,
    HealthComponent Health,
    CombatComponent Combat,
    TargetComponent Target,
    MonsterAiStateComponent AiState,
    CooldownComponent Cooldown,
    SpawnLinkComponent SpawnLink,
    MonsterStatusComponent Status,
    SummonLinkComponent Summon = default);

public readonly record struct MonsterStateUpdate(
    TransformComponent Transform,
    MovementComponent Movement,
    HealthComponent Health,
    CombatComponent Combat,
    TargetComponent Target,
    MonsterAiStateComponent AiState,
    CooldownComponent Cooldown,
    MonsterStatusComponent Status,
    SummonLinkComponent Summon = default);

public readonly record struct MonsterSnapshot(
    MonsterIdentityComponent Identity,
    TransformComponent Transform,
    MovementComponent Movement,
    HealthComponent Health,
    CombatComponent Combat,
    TargetComponent Target,
    MonsterAiStateComponent AiState,
    CooldownComponent Cooldown,
    SpawnLinkComponent SpawnLink,
    MonsterStatusComponent Status,
    SummonLinkComponent Summon = default);
