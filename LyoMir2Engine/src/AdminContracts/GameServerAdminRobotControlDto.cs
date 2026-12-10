namespace AdminContracts;

public sealed record GameServerAdminRobotOperationItemResultDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public string ConfigFileName { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotKickRequestDto
{
    public string Target { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotStartRequestDto
{
    public int Count { get; init; }

    public bool StartAiThread { get; init; } = true;

    public bool RequireMapExists { get; init; } = true;

    public bool ValidateMapCoordinates { get; init; } = true;

    public bool SkipExistingOnlineCharacters { get; init; } = true;
}

public sealed record GameServerAdminRobotStartResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset? QueuedAtUtc { get; init; }

    public int RequestedCount { get; init; }

    public int ConfiguredCount { get; init; }

    public int QueuedCount { get; init; }

    public int SkippedCount { get; init; }

    public int DuplicateCount { get; init; }

    public int ExistingOnlineCount { get; init; }

    public int MapInvalidCount { get; init; }

    public int LimitSkippedCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}

public sealed record GameServerAdminRobotKickResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset? QueuedAtUtc { get; init; }

    public string Target { get; init; } = string.Empty;

    public int ActiveAffected { get; init; }

    public int QueueAffected { get; init; }

    public string Message { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}

public sealed record GameServerAdminRobotConfigReloadRequestDto
{
    public string Target { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotConfigReloadResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset? QueuedAtUtc { get; init; }

    public string Target { get; init; } = string.Empty;

    public int Total { get; init; }

    public int Succeeded { get; init; }

    public int Failed { get; init; }

    public int KeptPrevious { get; init; }

    public int SkippedGhost { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> Messages { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}

public sealed record GameServerAdminRobotStateSnapshotResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset? QueuedAtUtc { get; init; }

    public string StateFilePath { get; init; } = string.Empty;

    public int CapturedActiveCount { get; init; }

    public int CapturedQueuedCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}

public sealed record GameServerAdminRobotStateRestoreRequestDto
{
    public string StateFilePath { get; init; } = string.Empty;

    public bool StartAiThread { get; init; } = true;

    public bool RequireMapExists { get; init; } = true;

    public bool ValidateMapCoordinates { get; init; } = true;

    public bool SkipExistingOnlineCharacters { get; init; } = true;
}

public sealed record GameServerAdminRobotStateRestoreResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset? QueuedAtUtc { get; init; }

    public string StateFilePath { get; init; } = string.Empty;

    public bool StateFileExists { get; init; }

    public int FileEntryCount { get; init; }

    public int QueuedCount { get; init; }

    public int SkippedCount { get; init; }

    public int DuplicateCount { get; init; }

    public int ExistingOnlineCount { get; init; }

    public int MapInvalidCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public IReadOnlyList<GameServerAdminRobotOperationItemResultDto> Items { get; init; } = Array.Empty<GameServerAdminRobotOperationItemResultDto>();
}
