namespace AdminContracts;

public sealed record GameServerAdminRobotItemDetailDto
{
    public string Area { get; init; } = string.Empty;

    public int SlotIndex { get; init; } = -1;

    public string SlotName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int ItemIndex { get; init; }

    public int MakeIndex { get; init; }

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();
}

public sealed record GameServerAdminRobotDetailDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Found { get; init; }

    public bool IsQueued { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public int SessionId { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string HomeMap { get; init; } = string.Empty;

    public int HomeX { get; init; }

    public int HomeY { get; init; }

    public string ManagedMapName { get; init; } = string.Empty;

    public int Level { get; init; }

    public int Job { get; init; }

    public int Gender { get; init; }

    public int Gold { get; init; }

    public int Hp { get; init; }

    public int MaxHp { get; init; }

    public int Mp { get; init; }

    public int MaxMp { get; init; }

    public bool AiStarted { get; init; }

    public bool ProtectStatus { get; init; }

    public bool ProtectOk { get; init; }

    public int ProtectTargetX { get; init; }

    public int ProtectTargetY { get; init; }

    public bool AutoRevivePending { get; init; }

    public int AutoReviveCount { get; init; }

    public bool CharacterStateRestored { get; init; }

    public bool AiConfigLoaded { get; init; }

    public string AiConfigResolvedFileName { get; init; } = string.Empty;

    public string AiConfigLoadMessage { get; init; } = string.Empty;

    public string CurrentTargetName { get; init; } = string.Empty;

    public string CurrentTargetMapName { get; init; } = string.Empty;

    public int CurrentTargetX { get; init; }

    public int CurrentTargetY { get; init; }

    public string CurrentTargetKind { get; init; } = string.Empty;

    public string BehaviorSummary { get; init; } = string.Empty;

    public int BagItemCount { get; init; }

    public int EquippedItemCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public IReadOnlyList<GameServerAdminRobotItemDetailDto> BagItems { get; init; } = Array.Empty<GameServerAdminRobotItemDetailDto>();

    public IReadOnlyList<GameServerAdminRobotItemDetailDto> EquippedItems { get; init; } = Array.Empty<GameServerAdminRobotItemDetailDto>();
}
