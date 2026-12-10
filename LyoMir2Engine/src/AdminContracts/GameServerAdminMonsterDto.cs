namespace AdminContracts;

public sealed record GameServerAdminMonsterDefinitionDto
{
    public int Index { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Race { get; init; }

    public int RaceImage { get; init; }

    public int Appearance { get; init; }

    public int Level { get; init; }

    public int LifeAttribute { get; init; }

    public int ViewRange { get; init; }

    public int Experience { get; init; }

    public int Hp { get; init; }

    public int Mp { get; init; }

    public int Ac { get; init; }

    public int Mac { get; init; }

    public int Dc { get; init; }

    public int MaxDc { get; init; }

    public int Mc { get; init; }

    public int Sc { get; init; }

    public int Speed { get; init; }

    public int HitPoint { get; init; }

    public int WalkSpeed { get; init; }

    public int WalkStep { get; init; }

    public int WalkWait { get; init; }

    public int AttackSpeed { get; init; }

    public int AntiPush { get; init; }

    public bool Aggro { get; init; }

    public bool Tame { get; init; }
}

public sealed record GameServerAdminMonsterSpawnDto
{
    public string MonsterName { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Range { get; init; }

    public int TargetCount { get; init; }

    public int ActiveCount { get; init; }

    public int InstanceCount { get; init; }

    public int RespawnMilliseconds { get; init; }

    public int MissionGenRate { get; init; }

    public int Race { get; init; }

    public bool MapLoaded { get; init; }
}

public sealed record GameServerAdminMonsterListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int DefinitionCount { get; init; }

    public int SpawnCount { get; init; }

    public IReadOnlyList<GameServerAdminMonsterDefinitionDto> Definitions { get; init; } = Array.Empty<GameServerAdminMonsterDefinitionDto>();

    public IReadOnlyList<GameServerAdminMonsterSpawnDto> Spawns { get; init; } = Array.Empty<GameServerAdminMonsterSpawnDto>();
}
