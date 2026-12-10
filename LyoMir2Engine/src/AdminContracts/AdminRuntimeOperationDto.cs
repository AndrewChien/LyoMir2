using System.Text.Json;

namespace AdminContracts;

public sealed record AdminRuntimeSnapshotRecordDto
{
    public string SnapshotId { get; init; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; }

    public string Service { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public string? ClientIp { get; init; }

    public string Action { get; init; } = string.Empty;

    public string SnapshotPath { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminRuntimeSnapshotPayloadDto
{
    public string SnapshotId { get; init; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; }

    public string Service { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public string? ClientIp { get; init; }

    public string Action { get; init; } = string.Empty;

    public JsonElement Payload { get; init; }
}
