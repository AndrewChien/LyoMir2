namespace AdminContracts;

public sealed record GameServerAdminGlobalValueItemDto
{
    public string Group { get; init; } = string.Empty;

    public int Index { get; init; }

    public string ValueType { get; init; } = string.Empty;

    public int IntegerValue { get; init; }

    public string StringValue { get; init; } = string.Empty;

    public string EffectiveValue { get; init; } = string.Empty;
}

public sealed record GameServerAdminGlobalValueListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Group { get; init; } = string.Empty;

    public int TotalCount { get; init; }

    public IReadOnlyList<GameServerAdminGlobalValueItemDto> Items { get; init; } = Array.Empty<GameServerAdminGlobalValueItemDto>();
}

public sealed record GameServerAdminGlobalValueUpsertRequestDto
{
    public string Group { get; init; } = string.Empty;

    public int Index { get; init; }

    public string Value { get; init; } = string.Empty;
}

public sealed record GameServerAdminGlobalValueMutationResultDto
{
    public bool Success { get; init; }

    public string Group { get; init; } = string.Empty;

    public int Index { get; init; }

    public string Value { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
