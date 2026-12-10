namespace AdminContracts;

public sealed record GameServerAdminDynamicVarItemDto
{
    public string Scope { get; init; } = "Global";

    public string Name { get; init; } = string.Empty;

    public string ValueType { get; init; } = string.Empty;

    public int IntegerValue { get; init; }

    public string StringValue { get; init; } = string.Empty;

    public string EffectiveValue { get; init; } = string.Empty;
}

public sealed record GameServerAdminDynamicVarListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalCount { get; init; }

    public IReadOnlyList<GameServerAdminDynamicVarItemDto> Items { get; init; } = Array.Empty<GameServerAdminDynamicVarItemDto>();
}

public sealed record GameServerAdminDynamicVarUpsertRequestDto
{
    public string Scope { get; init; } = "Global";

    public string MapName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;
}

public sealed record GameServerAdminDynamicVarMutationResultDto
{
    public bool Success { get; init; }

    public string Scope { get; init; } = "Global";

    public string MapName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
