using System;
using System.Collections.Generic;

namespace AdminContracts;

public sealed record GameServerAdminLogEntryDto
{
    public long Sequence { get; init; }

    public DateTimeOffset Timestamp { get; init; }

    public string Message { get; init; } = string.Empty;

    public string MessageType { get; init; } = string.Empty;

    public string MessageLevel { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string EventName { get; init; } = string.Empty;

    public IReadOnlyList<GameServerAdminLogFieldDto> Fields { get; init; } =
        Array.Empty<GameServerAdminLogFieldDto>();
}

public sealed record GameServerAdminLogFieldDto
{
    public string Key { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string ValueKind { get; init; } = string.Empty;

    public string TextValue { get; init; } = string.Empty;

    public long? IntegerValue { get; init; }

    public double? FloatingPointValue { get; init; }

    public bool? BooleanValue { get; init; }
}
