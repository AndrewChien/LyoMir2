namespace AdminContracts;

public sealed record GameServerAdminRobotEventListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalBufferedCount { get; init; }

    public IReadOnlyList<GameServerAdminRobotEventDto> Items { get; init; } = Array.Empty<GameServerAdminRobotEventDto>();
}

public sealed record GameServerAdminRobotEventDto
{
    public long Sequence { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string TypeName { get; init; } = string.Empty;

    public string Stage { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public int SessionId { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string Target { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string ConfigFileName { get; init; } = string.Empty;

    public int AttemptNumber { get; init; }

    public int AttemptCount { get; init; }

    public long ElapsedMilliseconds { get; init; }

    public string FieldSource { get; init; } = string.Empty;

    public string BeforeValue { get; init; } = string.Empty;

    public string AfterValue { get; init; } = string.Empty;
}
