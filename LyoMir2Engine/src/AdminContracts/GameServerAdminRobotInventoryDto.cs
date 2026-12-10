namespace AdminContracts;

public sealed record GameServerAdminRobotInventoryAddRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public int ItemIndex { get; init; }

    public int? Dura { get; init; }

    public int? DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotInventoryUpdateRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Area { get; init; } = string.Empty;

    public int SlotIndex { get; init; } = -1;

    public int MakeIndex { get; init; }

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotInventoryDeleteRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Area { get; init; } = string.Empty;

    public int SlotIndex { get; init; } = -1;

    public int MakeIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotInventoryEquipRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public int MakeIndex { get; init; }

    public int SlotIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotInventoryUnequipRequestDto
{
    public string CharacterName { get; init; } = string.Empty;

    public int SlotIndex { get; init; } = -1;

    public int MakeIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotInventoryMutationResultDto
{
    public bool Success { get; init; }

    public DateTimeOffset AppliedAtUtc { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public GameServerAdminRobotItemDetailDto? Item { get; init; }

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}
