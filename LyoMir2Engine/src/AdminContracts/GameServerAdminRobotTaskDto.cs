namespace AdminContracts;

public sealed record GameServerAdminRobotTaskListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalBufferedCount { get; init; }

    public int RunningCount { get; init; }

    public int QueuedCount { get; init; }

    public int CompletedCount { get; init; }

    public IReadOnlyList<GameServerAdminRobotTaskDto> Items { get; init; } = Array.Empty<GameServerAdminRobotTaskDto>();
}

public sealed record GameServerAdminRobotTaskDto
{
    public string TaskId { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTimeOffset StartedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }

    public long DurationMilliseconds { get; init; }

    public bool CanCancel { get; init; }

    public DateTimeOffset? CancellationRequestedAtUtc { get; init; }

    public string CancellationRequestedBy { get; init; } = string.Empty;

    public string CancellationReason { get; init; } = string.Empty;

    public DateTimeOffset? LastStepOccurredAtUtc { get; init; }

    public long LastStepElapsedMilliseconds { get; init; }

    public long LastStepDurationMilliseconds { get; init; }

    public int ProgressPercent { get; init; }

    public int StepCount { get; init; }

    public int TotalItemCount { get; init; }

    public int PlannedItemCount { get; init; }

    public int SuccessItemCount { get; init; }

    public int WarningItemCount { get; init; }

    public int ErrorItemCount { get; init; }

    public string LastCategory { get; init; } = string.Empty;

    public string LastCharacterName { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public bool CanRollback { get; init; }

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackTarget { get; init; } = string.Empty;

    public string RollbackSummary { get; init; } = string.Empty;

    public string RollbackDetail { get; init; } = string.Empty;

    public string RollbackStateFilePath { get; init; } = string.Empty;

    public string RollbackTaskId { get; init; } = string.Empty;

    public DateTimeOffset? RollbackRequestedAtUtc { get; init; }

    public string RollbackRequestedBy { get; init; } = string.Empty;

    public string RollbackReason { get; init; } = string.Empty;

    public IReadOnlyList<GameServerAdminRobotTaskStepDto> RecentSteps { get; init; } = Array.Empty<GameServerAdminRobotTaskStepDto>();
}

public sealed record GameServerAdminRobotTaskStepDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public long ElapsedMilliseconds { get; init; }

    public long DurationMilliseconds { get; init; }

    public string Category { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotTaskCancelRequestDto
{
    public string TaskId { get; init; } = string.Empty;

    public string RequestedBy { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotTaskCancelResultDto
{
    public bool Success { get; init; }

    public string TaskId { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTimeOffset RequestedAtUtc { get; init; }

    public bool AlreadyRequested { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotTaskRollbackRequestDto
{
    public string TaskId { get; init; } = string.Empty;

    public string RequestedBy { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotTaskRollbackResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string SourceTaskId { get; init; } = string.Empty;

    public string TaskId { get; init; } = string.Empty;

    public string TaskStatus { get; init; } = string.Empty;

    public DateTimeOffset RequestedAtUtc { get; init; }

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackTarget { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
