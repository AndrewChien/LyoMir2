using AdminContracts;
using System.Collections.Concurrent;

namespace GameSvr;

public sealed class GameAdminRobotTaskRollbackPlan
{
    public string SourceTaskId { get; init; } = string.Empty;

    public string SourceAction { get; init; } = string.Empty;

    public string SourceTarget { get; init; } = string.Empty;

    public string RollbackAction { get; init; } = string.Empty;

    public string RollbackTarget { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string StateFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> CharacterNames { get; init; } = Array.Empty<string>();
}

public sealed class GameAdminRobotTaskTracker
{
    private readonly ConcurrentDictionary<string, RobotTaskState> tasks = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<string> order = new();
    private readonly object trimSync = new();

    public int Capacity { get; }

    public GameAdminRobotTaskTracker(int capacity = 500)
    {
        Capacity = Math.Max(50, capacity);
    }

    public void Begin(string taskId, string action, string target, string detail)
    {
        BeginCore(taskId, action, target, detail, "Running", "GameSvr 已接收假人控制任务。", "Started");
    }

    public void BeginQueued(string taskId, string action, string target, string detail)
    {
        BeginCore(taskId, action, target, detail, "Queued", "GameSvr 已将假人控制任务加入后台队列。", "Queued");
    }

    private void BeginCore(string taskId, string action, string target, string detail, string status, string summary, string category)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var state = new RobotTaskState
        {
            TaskId = taskId.Trim(),
            Action = Normalize(action),
            Target = Normalize(target),
            Status = Normalize(status),
            StartedAtUtc = now,
            UpdatedAtUtc = now,
            ProgressPercent = 0,
            Summary = Normalize(summary),
            Detail = Normalize(detail),
            CancellationSource = new CancellationTokenSource()
        };
        state.AddStep(category, state.Target, "正常", state.Summary, state.Detail, now);
        tasks[state.TaskId] = state;
        order.Enqueue(state.TaskId);
        TrimIfNeeded();
    }

    public void MarkRunning(string taskId, string summary, string detail)
    {
        if (string.IsNullOrWhiteSpace(taskId) || !tasks.TryGetValue(taskId, out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!IsActiveStatus(state.Status))
                {
                    return;
                }

                if (!string.Equals(state.Status, "Cancelling", StringComparison.OrdinalIgnoreCase))
                {
                    state.Status = "Running";
                }

                state.UpdatedAtUtc = now;
                state.Summary = Normalize(summary);
                state.Detail = Normalize(detail);
                state.LastCategory = "Running";
                state.LastCharacterName = state.Target;
                state.ProgressPercent = Math.Max(state.ProgressPercent, 3);
                state.AddStep("Running", state.Target, "正常", state.Summary, state.Detail, now);
            }
        }
    }

    public void SetPlan(string taskId, int plannedItemCount, string summary = null, string detail = null)
    {
        if (string.IsNullOrWhiteSpace(taskId) || !tasks.TryGetValue(taskId, out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                state.PlannedItemCount = Math.Max(state.PlannedItemCount, Math.Max(0, plannedItemCount));
                state.UpdatedAtUtc = now;
                if (!string.IsNullOrWhiteSpace(summary))
                {
                    state.Summary = Normalize(summary);
                }

                if (!string.IsNullOrWhiteSpace(detail))
                {
                    state.Detail = Normalize(detail);
                }

                if (IsActiveStatus(state.Status))
                {
                    state.ProgressPercent = Math.Max(state.ProgressPercent, 5);
                }

                state.LastCategory = "Plan";
                state.LastCharacterName = state.Target;
                state.AddStep(
                    "Plan",
                    state.Target,
                    "正常",
                    string.IsNullOrWhiteSpace(summary) ? "假人控制任务已生成计划对象数。" : summary,
                    string.IsNullOrWhiteSpace(detail) ? "计划对象数: " + state.PlannedItemCount : detail,
                    now);
            }
        }
    }

    public void RecordStep(
        string taskId,
        string category,
        string characterName,
        string summary,
        string detail,
        string severity,
        bool countAsItem = false)
    {
        if (string.IsNullOrWhiteSpace(taskId) || !tasks.TryGetValue(taskId, out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                state.UpdatedAtUtc = now;
                state.LastCategory = Normalize(category);
                state.LastCharacterName = Normalize(characterName);
                state.Summary = Normalize(summary);
                state.Detail = Normalize(detail);
                state.AddStep(category, characterName, severity, summary, detail, now);
                if (countAsItem)
                {
                    state.TotalItemCount++;
                    if (IsError(severity))
                    {
                        state.ErrorItemCount++;
                    }
                    else if (IsWarning(severity))
                    {
                        state.WarningItemCount++;
                    }
                    else
                    {
                        state.SuccessItemCount++;
                    }

                    if (state.PlannedItemCount > 0)
                    {
                        var ratio = Math.Clamp((double)state.TotalItemCount / state.PlannedItemCount, 0d, 1d);
                        state.ProgressPercent = Math.Clamp(10 + (int)Math.Round(ratio * 80d), 10, 90);
                    }
                    else
                    {
                        state.ProgressPercent = Math.Clamp(10 + Math.Min(80, state.TotalItemCount * 4), 10, 90);
                    }
                }
                else if (IsActiveStatus(state.Status))
                {
                    state.ProgressPercent = Math.Max(state.ProgressPercent, 5);
                }
            }
        }
    }

    public void SetRollbackPlan(
        string taskId,
        string rollbackAction,
        string rollbackTarget,
        string summary,
        string detail,
        string stateFilePath,
        IReadOnlyList<string> characterNames)
    {
        if (string.IsNullOrWhiteSpace(taskId) || !tasks.TryGetValue(taskId, out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                state.RollbackAction = Normalize(rollbackAction);
                state.RollbackTarget = Normalize(rollbackTarget);
                state.RollbackSummary = Normalize(summary);
                state.RollbackDetail = Normalize(detail);
                state.RollbackStateFilePath = Normalize(stateFilePath);
                state.RollbackCharacterNames = (characterNames ?? Array.Empty<string>())
                    .Where(item => !string.IsNullOrWhiteSpace(item))
                    .Select(item => item.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                state.UpdatedAtUtc = now;
                state.AddStep(
                    "RollbackPlan",
                    string.IsNullOrWhiteSpace(state.RollbackTarget) ? state.Target : state.RollbackTarget,
                    "正常",
                    string.IsNullOrWhiteSpace(state.RollbackSummary) ? "已生成业务回滚计划。" : state.RollbackSummary,
                    state.RollbackDetail,
                    now);
            }
        }
    }

    public bool TryGetRollbackPlan(string taskId, out GameAdminRobotTaskRollbackPlan plan, out string reason)
    {
        plan = null;
        reason = string.Empty;
        var normalizedTaskId = Normalize(taskId);
        if (string.IsNullOrWhiteSpace(normalizedTaskId))
        {
            reason = "任务 ID 不能为空。";
            return false;
        }

        if (!tasks.TryGetValue(normalizedTaskId, out var state))
        {
            reason = "未找到指定假人控制任务。";
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (IsActiveStatus(state.Status))
                {
                    reason = "任务尚未结束，不能执行业务回滚。";
                    return false;
                }

                if (state.RollbackRequestedAtUtc.HasValue)
                {
                    reason = "该任务已经提交过业务回滚，回滚任务 ID: " + state.RollbackTaskId;
                    return false;
                }

                if (string.IsNullOrWhiteSpace(state.RollbackAction))
                {
                    reason = "该任务没有可自动执行的业务回滚计划。";
                    return false;
                }

                plan = new GameAdminRobotTaskRollbackPlan
                {
                    SourceTaskId = state.TaskId,
                    SourceAction = state.Action,
                    SourceTarget = state.Target,
                    RollbackAction = state.RollbackAction,
                    RollbackTarget = state.RollbackTarget,
                    Summary = state.RollbackSummary,
                    Detail = state.RollbackDetail,
                    StateFilePath = state.RollbackStateFilePath,
                    CharacterNames = state.RollbackCharacterNames.ToArray()
                };
                return true;
            }
        }
    }

    public void MarkRollbackRequested(string sourceTaskId, string rollbackTaskId, string requestedBy, string reason)
    {
        if (string.IsNullOrWhiteSpace(sourceTaskId) || !tasks.TryGetValue(sourceTaskId.Trim(), out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                state.RollbackTaskId = Normalize(rollbackTaskId);
                state.RollbackRequestedAtUtc = now;
                state.RollbackRequestedBy = Normalize(requestedBy);
                state.RollbackReason = string.IsNullOrWhiteSpace(reason)
                    ? "运营请求执行业务回滚。"
                    : reason.Trim();
                state.UpdatedAtUtc = now;
                state.AddStep(
                    "RollbackRequested",
                    string.IsNullOrWhiteSpace(state.RollbackTarget) ? state.Target : state.RollbackTarget,
                    "警告",
                    "已提交业务回滚任务。",
                    "回滚任务 ID: " + state.RollbackTaskId + "；请求人: " + state.RollbackRequestedBy + "；原因: " + state.RollbackReason,
                    now);
            }
        }
    }

    public CancellationTokenSource CreateLinkedCancellationTokenSource(string taskId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(taskId)
            && tasks.TryGetValue(taskId, out var state)
            && state.CancellationSource is not null)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, state.CancellationSource.Token);
        }

        return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    }

    public GameServerAdminRobotTaskCancelResultDto RequestCancel(string taskId, string requestedBy, string reason)
    {
        var normalizedTaskId = Normalize(taskId);
        var now = DateTimeOffset.UtcNow;
        if (string.IsNullOrWhiteSpace(normalizedTaskId))
        {
            return new GameServerAdminRobotTaskCancelResultDto
            {
                Success = false,
                RequestedAtUtc = now,
                Summary = "任务 ID 不能为空。",
                Reason = "任务 ID 不能为空。"
            };
        }

        if (!tasks.TryGetValue(normalizedTaskId, out var state))
        {
            return new GameServerAdminRobotTaskCancelResultDto
            {
                Success = false,
                TaskId = normalizedTaskId,
                RequestedAtUtc = now,
                Summary = "未找到指定假人控制任务。",
                Reason = "未找到指定假人控制任务。"
            };
        }

        var normalizedReason = Normalize(reason);
        var normalizedActor = Normalize(requestedBy);
        var shouldSignalCancellation = false;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!IsActiveStatus(state.Status))
                {
                    return new GameServerAdminRobotTaskCancelResultDto
                    {
                        Success = false,
                        TaskId = state.TaskId,
                        Status = state.Status,
                        RequestedAtUtc = now,
                        Summary = "任务已经结束，不能再取消。",
                        Reason = "任务状态: " + state.Status
                    };
                }

                if (state.CancellationRequestedAtUtc.HasValue)
                {
                    return new GameServerAdminRobotTaskCancelResultDto
                    {
                        Success = true,
                        TaskId = state.TaskId,
                        Status = state.Status,
                        RequestedAtUtc = state.CancellationRequestedAtUtc.Value,
                        AlreadyRequested = true,
                        Summary = "该任务已收到取消请求，正在等待服务端检查点中断。",
                        Reason = state.CancellationReason
                    };
                }

                state.Status = "Cancelling";
                state.UpdatedAtUtc = now;
                state.CancellationRequestedAtUtc = now;
                state.CancellationRequestedBy = normalizedActor;
                state.CancellationReason = string.IsNullOrWhiteSpace(normalizedReason)
                    ? "运营请求取消运行中的假人控制任务。"
                    : normalizedReason;
                state.Summary = "已请求取消假人控制任务，等待服务端检查点中断。";
                state.Detail = "请求人: " + (string.IsNullOrWhiteSpace(normalizedActor) ? "-" : normalizedActor)
                    + "；原因: " + state.CancellationReason;
                state.LastCategory = "CancelRequested";
                state.LastCharacterName = state.Target;
                state.ProgressPercent = Math.Max(state.ProgressPercent, 5);
                state.AddStep("CancelRequested", state.Target, "警告", state.Summary, state.Detail, now);
                shouldSignalCancellation = true;
            }
        }

        if (shouldSignalCancellation)
        {
            state.RequestCancellation();
        }

        return new GameServerAdminRobotTaskCancelResultDto
        {
            Success = true,
            TaskId = state.TaskId,
            Status = state.Status,
            RequestedAtUtc = now,
            Summary = "已请求取消假人控制任务，服务端会在下一个检查点中断。",
            Reason = state.CancellationReason
        };
    }

    public void Complete(string taskId, bool success, string summary, string detail)
    {
        SetTerminalStatus(taskId, success ? "Completed" : "Failed", success ? "正常" : "错误", summary, detail);
    }

    public void Interrupt(string taskId, string summary, string detail)
    {
        SetTerminalStatus(taskId, "Interrupted", "警告", summary, detail);
    }

    public GameServerAdminRobotTaskListDto GetRecent(int take = 100, string status = null, string action = null)
    {
        var snapshot = tasks.Values.Select(item => item.ToDto()).ToArray();
        IEnumerable<GameServerAdminRobotTaskDto> query = snapshot;
        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(item => item.Status.Contains(normalizedStatus, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var normalizedAction = action.Trim();
            query = query.Where(item => item.Action.Contains(normalizedAction, StringComparison.OrdinalIgnoreCase));
        }

        return new GameServerAdminRobotTaskListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalBufferedCount = snapshot.Length,
            RunningCount = snapshot.Count(item => IsRunningStatus(item.Status)),
            QueuedCount = snapshot.Count(item => IsQueuedStatus(item.Status)),
            CompletedCount = snapshot.Count(item => !IsActiveStatus(item.Status)),
            Items = query
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.StartedAtUtc)
                .Take(Math.Clamp(take, 1, Capacity))
                .ToArray()
        };
    }

    private void SetTerminalStatus(string taskId, string status, string severity, string summary, string detail)
    {
        if (string.IsNullOrWhiteSpace(taskId) || !tasks.TryGetValue(taskId, out var state))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 18, "GameSvr/GameAdminRobotTaskTracker.cs :: state.SyncRoot"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                state.Status = status;
                state.UpdatedAtUtc = now;
                state.CompletedAtUtc = now;
                state.ProgressPercent = 100;
                state.Summary = Normalize(summary);
                state.Detail = Normalize(detail);
                state.LastCategory = status;
                state.AddStep(status, state.Target, severity, summary, detail, now);
            }
        }
    }

    private void TrimIfNeeded()
    {
        if (tasks.Count <= Capacity)
        {
            return;
        }

        List<RobotTaskState> removedTasks = null;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(trimSync, 20, "GameSvr/GameAdminRobotTaskTracker.cs :: trimSync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                while (tasks.Count > Capacity && order.TryDequeue(out var taskId))
                {
                    if (tasks.TryGetValue(taskId, out var state)
                        && IsActiveStatus(state.Status))
                    {
                        order.Enqueue(taskId);
                        break;
                    }

                    if (tasks.TryRemove(taskId, out var removed))
                    {
                        removedTasks ??= new List<RobotTaskState>();
                        removedTasks.Add(removed);
                    }
                }
            }
        }

        if (removedTasks != null)
        {
            foreach (var removed in removedTasks)
            {
                removed.DisposeCancellationSource();
            }
        }
    }

    private static bool IsActiveStatus(string status)
    {
        return IsQueuedStatus(status) || IsRunningStatus(status);
    }

    private static bool IsQueuedStatus(string status)
    {
        return string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRunningStatus(string status)
    {
        return string.Equals(status, "Running", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "Cancelling", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsError(string severity)
    {
        return !string.IsNullOrWhiteSpace(severity)
            && (severity.Contains("错误", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("失败", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("Error", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("Fail", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsWarning(string severity)
    {
        return !string.IsNullOrWhiteSpace(severity)
            && (severity.Contains("警告", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("跳过", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("Warning", StringComparison.OrdinalIgnoreCase)
                || severity.Contains("Skip", StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalize(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private sealed class RobotTaskState
    {
        private readonly Queue<GameServerAdminRobotTaskStepDto> recentSteps = new();

        public object SyncRoot { get; } = new();

        public string TaskId { get; init; } = string.Empty;

        public string Action { get; init; } = string.Empty;

        public string Target { get; init; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public CancellationTokenSource CancellationSource { get; init; } = new();

        public DateTimeOffset StartedAtUtc { get; init; }

        public DateTimeOffset UpdatedAtUtc { get; set; }

        public DateTimeOffset? CompletedAtUtc { get; set; }

        public DateTimeOffset? CancellationRequestedAtUtc { get; set; }

        public string CancellationRequestedBy { get; set; } = string.Empty;

        public string CancellationReason { get; set; } = string.Empty;

        public DateTimeOffset? LastStepOccurredAtUtc { get; set; }

        public long LastStepElapsedMilliseconds { get; set; }

        public long LastStepDurationMilliseconds { get; set; }

        public int ProgressPercent { get; set; }

        public int StepCount { get; set; }

        public int TotalItemCount { get; set; }

        public int PlannedItemCount { get; set; }

        public int SuccessItemCount { get; set; }

        public int WarningItemCount { get; set; }

        public int ErrorItemCount { get; set; }

        public string LastCategory { get; set; } = string.Empty;

        public string LastCharacterName { get; set; } = string.Empty;

        public string Summary { get; set; } = string.Empty;

        public string Detail { get; set; } = string.Empty;

        public string RollbackAction { get; set; } = string.Empty;

        public string RollbackTarget { get; set; } = string.Empty;

        public string RollbackSummary { get; set; } = string.Empty;

        public string RollbackDetail { get; set; } = string.Empty;

        public string RollbackStateFilePath { get; set; } = string.Empty;

        public IReadOnlyList<string> RollbackCharacterNames { get; set; } = Array.Empty<string>();

        public string RollbackTaskId { get; set; } = string.Empty;

        public DateTimeOffset? RollbackRequestedAtUtc { get; set; }

        public string RollbackRequestedBy { get; set; } = string.Empty;

        public string RollbackReason { get; set; } = string.Empty;

        public void RequestCancellation()
        {
            try
            {
                CancellationSource.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public void DisposeCancellationSource()
        {
            try
            {
                CancellationSource.Dispose();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public void AddStep(string category, string characterName, string severity, string summary, string detail, DateTimeOffset occurredAtUtc)
        {
            var elapsedMilliseconds = Math.Max(0, (long)(occurredAtUtc - StartedAtUtc).TotalMilliseconds);
            var durationMilliseconds = LastStepOccurredAtUtc.HasValue
                ? Math.Max(0, (long)(occurredAtUtc - LastStepOccurredAtUtc.Value).TotalMilliseconds)
                : 0;

            StepCount++;
            LastStepOccurredAtUtc = occurredAtUtc;
            LastStepElapsedMilliseconds = elapsedMilliseconds;
            LastStepDurationMilliseconds = durationMilliseconds;

            recentSteps.Enqueue(new GameServerAdminRobotTaskStepDto
            {
                OccurredAtUtc = occurredAtUtc,
                ElapsedMilliseconds = elapsedMilliseconds,
                DurationMilliseconds = durationMilliseconds,
                Category = Normalize(category),
                CharacterName = Normalize(characterName),
                Severity = Normalize(severity),
                Summary = Normalize(summary),
                Detail = Normalize(detail)
            });

            while (recentSteps.Count > 20)
            {
                recentSteps.Dequeue();
            }
        }

        public GameServerAdminRobotTaskDto ToDto()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 19, "GameSvr/GameAdminRobotTaskTracker.cs :: SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var finishedAt = CompletedAtUtc ?? DateTimeOffset.UtcNow;
                    return new GameServerAdminRobotTaskDto
                    {
                        TaskId = TaskId,
                        Action = Action,
                        Target = Target,
                        Status = Status,
                        StartedAtUtc = StartedAtUtc,
                        UpdatedAtUtc = UpdatedAtUtc,
                        CompletedAtUtc = CompletedAtUtc,
                        DurationMilliseconds = Math.Max(0, (long)(finishedAt - StartedAtUtc).TotalMilliseconds),
                        CanCancel = IsActiveStatus(Status) && !CancellationRequestedAtUtc.HasValue,
                        CancellationRequestedAtUtc = CancellationRequestedAtUtc,
                        CancellationRequestedBy = CancellationRequestedBy,
                        CancellationReason = CancellationReason,
                        LastStepOccurredAtUtc = LastStepOccurredAtUtc,
                        LastStepElapsedMilliseconds = LastStepElapsedMilliseconds,
                        LastStepDurationMilliseconds = LastStepDurationMilliseconds,
                        ProgressPercent = ProgressPercent,
                        StepCount = StepCount,
                        TotalItemCount = TotalItemCount,
                        PlannedItemCount = PlannedItemCount,
                        SuccessItemCount = SuccessItemCount,
                        WarningItemCount = WarningItemCount,
                        ErrorItemCount = ErrorItemCount,
                        LastCategory = LastCategory,
                        LastCharacterName = LastCharacterName,
                        Summary = Summary,
                        Detail = Detail,
                        CanRollback = !IsActiveStatus(Status)
                            && !RollbackRequestedAtUtc.HasValue
                            && !string.IsNullOrWhiteSpace(RollbackAction),
                        RollbackAction = RollbackAction,
                        RollbackTarget = RollbackTarget,
                        RollbackSummary = RollbackSummary,
                        RollbackDetail = RollbackDetail,
                        RollbackStateFilePath = RollbackStateFilePath,
                        RollbackTaskId = RollbackTaskId,
                        RollbackRequestedAtUtc = RollbackRequestedAtUtc,
                        RollbackRequestedBy = RollbackRequestedBy,
                        RollbackReason = RollbackReason,
                        RecentSteps = recentSteps.ToArray()
                    };
                }
            }
        }
    }
}
