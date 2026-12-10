namespace AdminContracts;

public sealed record RuntimeTuningIntRangeDto
{
    public int Minimum { get; init; }

    public int Maximum { get; init; }

    public string Unit { get; init; } = string.Empty;
}

public sealed record RuntimeTuningChangeDto
{
    public string Key { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public int Before { get; init; }

    public int After { get; init; }

    public string Unit { get; init; } = string.Empty;
}

public sealed record RuntimeTuningValidationErrorDto
{
    public string Key { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}

public sealed record GameServerRuntimeTuningValuesDto
{
    public int NonCriticalAiDecisionsPerTick { get; init; }

    public int BroadcastMaxBatchBytes { get; init; }

    public int BroadcastMaxBatchMessages { get; init; }

    public int MaxMonsterSpawnsPerTick { get; init; }
}

public sealed record GameServerRuntimeTuningLimitsDto
{
    public RuntimeTuningIntRangeDto NonCriticalAiDecisionsPerTick { get; init; } = new();

    public RuntimeTuningIntRangeDto BroadcastMaxBatchBytes { get; init; } = new();

    public RuntimeTuningIntRangeDto BroadcastMaxBatchMessages { get; init; } = new();

    public RuntimeTuningIntRangeDto MaxMonsterSpawnsPerTick { get; init; } = new();
}

public sealed record GameServerRuntimeTuningSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public long RequestedVersion { get; init; }

    public long AppliedVersion { get; init; }

    public bool Pending { get; init; }

    public GameServerRuntimeTuningValuesDto StartupDefaults { get; init; } = new();

    public GameServerRuntimeTuningValuesDto Requested { get; init; } = new();

    public GameServerRuntimeTuningValuesDto Applied { get; init; } = new();

    public GameServerRuntimeTuningLimitsDto Limits { get; init; } = new();

    public DateTimeOffset RequestedAtUtc { get; init; }

    public DateTimeOffset AppliedAtUtc { get; init; }

    public long AppliedAtWorldTick { get; init; }

    public string RequestedBy { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerRuntimeTuningUpdateRequestDto
{
    public long ExpectedVersion { get; init; }

    public GameServerRuntimeTuningValuesDto Values { get; init; } = new();

    public bool RestoreStartupDefaults { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerRuntimeTuningPreviewDto
{
    public bool Valid { get; init; }

    public bool VersionConflict { get; init; }

    public string Message { get; init; } = string.Empty;

    public long CurrentVersion { get; init; }

    public GameServerRuntimeTuningValuesDto Target { get; init; } = new();

    public IReadOnlyList<RuntimeTuningChangeDto> Changes { get; init; } = Array.Empty<RuntimeTuningChangeDto>();

    public IReadOnlyList<RuntimeTuningValidationErrorDto> Errors { get; init; } = Array.Empty<RuntimeTuningValidationErrorDto>();
}

public sealed record GameServerRuntimeTuningUpdateResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public bool VersionConflict { get; init; }

    public string Message { get; init; } = string.Empty;

    public GameServerRuntimeTuningSnapshotDto Snapshot { get; init; } = new();
}

public sealed record DatabaseServerRuntimeTuningValuesDto
{
    public int SaveBatchSize { get; init; }
}

public sealed record DatabaseServerRuntimeTuningSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public long AppliedVersion { get; init; }

    public DatabaseServerRuntimeTuningValuesDto StartupDefaults { get; init; } = new();

    public DatabaseServerRuntimeTuningValuesDto Applied { get; init; } = new();

    public RuntimeTuningIntRangeDto SaveBatchSizeLimit { get; init; } = new();

    public DateTimeOffset AppliedAtUtc { get; init; }

    public string AppliedBy { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record DatabaseServerRuntimeTuningUpdateRequestDto
{
    public long ExpectedVersion { get; init; }

    public DatabaseServerRuntimeTuningValuesDto Values { get; init; } = new();

    public bool RestoreStartupDefaults { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record DatabaseServerRuntimeTuningPreviewDto
{
    public bool Valid { get; init; }

    public bool VersionConflict { get; init; }

    public string Message { get; init; } = string.Empty;

    public long CurrentVersion { get; init; }

    public DatabaseServerRuntimeTuningValuesDto Target { get; init; } = new();

    public IReadOnlyList<RuntimeTuningChangeDto> Changes { get; init; } = Array.Empty<RuntimeTuningChangeDto>();

    public IReadOnlyList<RuntimeTuningValidationErrorDto> Errors { get; init; } = Array.Empty<RuntimeTuningValidationErrorDto>();
}

public sealed record DatabaseServerRuntimeTuningUpdateResultDto
{
    public bool Success { get; init; }

    public bool VersionConflict { get; init; }

    public string Message { get; init; } = string.Empty;

    public DatabaseServerRuntimeTuningSnapshotDto Snapshot { get; init; } = new();
}
