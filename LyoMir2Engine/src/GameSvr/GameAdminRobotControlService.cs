using AdminContracts;
using GameSvr.Scripting;
using SystemModule.Common;

namespace GameSvr;

public sealed class GameAdminRobotControlService
{
    internal const int RobotControlQueueCapacity = 256;
    private readonly GameAdminRobotTaskTracker taskTracker;
    private readonly BoundedPayloadChannel<QueuedRobotControlWorkItem> queuedTasks = new(
        RobotControlQueueCapacity,
        RobotControlQueueCapacity,
        static _ => 1);
    private int queuedTaskWorkerStarted;

    public GameAdminRobotControlService(GameAdminRobotTaskTracker taskTracker)
    {
        this.taskTracker = taskTracker;
    }

    public GameServerAdminRobotStartResultDto EnqueueStartConfiguredRobots(GameServerAdminRobotStartRequestDto request)
    {
        var target = "Start:" + (request?.Count ?? 0);
        var taskId = BeginQueuedRobotControlTask("补足上线", target, "请求数量: " + (request?.Count ?? 0));
        taskTracker.SetPlan(taskId, EstimateStartPlanItemCount(request), "补足上线任务已排队，等待后台执行。", "请求数量: " + (request?.Count ?? 0));
        bool accepted = EnqueueRobotControlWork(taskId, "补足上线", target, token => ExecuteStartConfiguredRobots(taskId, request, token));
        string summary = accepted ? BuildAcceptedSummary(taskId, "补足上线") : BuildQueueRejectedSummary(taskId);
        return new GameServerAdminRobotStartResultDto
        {
            Success = accepted,
            Accepted = accepted,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            QueuedAtUtc = DateTimeOffset.UtcNow,
            RequestedCount = request?.Count ?? 0,
            Summary = summary,
            Message = summary,
            RollbackAction = "KickCharacters",
            RollbackSummary = "任务完成后可在服务端任务台账回滚，系统会停止本次补足加入队列或上线的角色。"
        };
    }

    public GameServerAdminRobotKickResultDto EnqueueKick(string target)
    {
        var normalizedTarget = (target ?? string.Empty).Trim();
        var taskTarget = "Kick:" + normalizedTarget;
        var taskId = BeginQueuedRobotControlTask("停止假人", taskTarget, "请求目标: " + normalizedTarget);
        taskTracker.SetPlan(taskId, EstimateKickPlanItemCount(normalizedTarget), "停止假人任务已排队，等待后台执行。", "请求目标: " + normalizedTarget);
        bool accepted = EnqueueRobotControlWork(taskId, "停止假人", taskTarget, token => ExecuteKick(taskId, normalizedTarget, token));
        return new GameServerAdminRobotKickResultDto
        {
            Success = accepted,
            Accepted = accepted,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            QueuedAtUtc = DateTimeOffset.UtcNow,
            Target = normalizedTarget,
            Message = accepted ? BuildAcceptedSummary(taskId, "停止假人") : BuildQueueRejectedSummary(taskId),
            RollbackAction = "RestoreState",
            RollbackSummary = "任务执行前会保存专用假人运行态快照，完成后可在服务端任务台账回滚并恢复到待上线队列。"
        };
    }

    public GameServerAdminRobotConfigReloadResultDto EnqueueReloadConfigs(string target)
    {
        var normalizedTarget = (target ?? string.Empty).Trim();
        var taskTarget = "ReloadConfig:" + normalizedTarget;
        var taskId = BeginQueuedRobotControlTask("重载配置", taskTarget, "请求目标: " + normalizedTarget);
        taskTracker.SetPlan(taskId, EstimateReloadPlanItemCount(normalizedTarget), "重载配置任务已排队，等待后台执行。", "请求目标: " + normalizedTarget);
        bool accepted = EnqueueRobotControlWork(taskId, "重载配置", taskTarget, token => ExecuteReloadConfigs(taskId, normalizedTarget, token));
        string summary = accepted ? BuildAcceptedSummary(taskId, "重载配置") : BuildQueueRejectedSummary(taskId);
        return new GameServerAdminRobotConfigReloadResultDto
        {
            Success = accepted,
            Accepted = accepted,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            QueuedAtUtc = DateTimeOffset.UtcNow,
            Target = normalizedTarget,
            Summary = summary,
            Message = summary,
            RollbackSummary = "配置重载不会自动改写配置文件；如结果异常，请按任务逐对象结果重新重载或从配置备份恢复。"
        };
    }

    public GameServerAdminRobotStateSnapshotResultDto EnqueueSaveRuntimeStateSnapshot()
    {
        var taskId = BeginQueuedRobotControlTask("保存运行态", "StateSnapshot", "请求保存当前假人运行态快照。");
        taskTracker.SetPlan(taskId, EstimateAllRobotPlanItemCount(), "保存运行态任务已排队，等待后台执行。", "目标: 当前活动假人与待上线队列。");
        bool accepted = EnqueueRobotControlWork(taskId, "保存运行态", "StateSnapshot", token => ExecuteSaveRuntimeStateSnapshot(taskId, token));
        string summary = accepted ? BuildAcceptedSummary(taskId, "保存运行态") : BuildQueueRejectedSummary(taskId);
        return new GameServerAdminRobotStateSnapshotResultDto
        {
            Success = accepted,
            Accepted = accepted,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            QueuedAtUtc = DateTimeOffset.UtcNow,
            Summary = summary,
            Message = summary
        };
    }

    public GameServerAdminRobotStateRestoreResultDto EnqueueRestoreRuntimeStateSnapshot(GameServerAdminRobotStateRestoreRequestDto request = null)
    {
        var taskId = BeginQueuedRobotControlTask("恢复运行态", "StateRestore", "请求恢复假人运行态快照。");
        taskTracker.SetPlan(taskId, EstimateRestorePlanItemCount(request), "恢复运行态任务已排队，等待后台执行。", "目标: " + ResolveRestoreTargetSummary(request));
        bool accepted = EnqueueRobotControlWork(taskId, "恢复运行态", "StateRestore", token => ExecuteRestoreRuntimeStateSnapshot(taskId, request, token));
        string summary = accepted ? BuildAcceptedSummary(taskId, "恢复运行态") : BuildQueueRejectedSummary(taskId);
        return new GameServerAdminRobotStateRestoreResultDto
        {
            Success = accepted,
            Accepted = accepted,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            QueuedAtUtc = DateTimeOffset.UtcNow,
            StateFilePath = ResolveDisplayStateFilePath(request?.StateFilePath),
            Summary = summary,
            Message = summary,
            RollbackAction = "KickCharacters",
            RollbackSummary = "任务完成后可在服务端任务台账回滚，系统会停止本次恢复加入队列或上线的角色。"
        };
    }

    public GameServerAdminRobotTaskRollbackResultDto EnqueueRollbackTask(
        string sourceTaskId,
        string requestedBy,
        string reason)
    {
        var requestedAtUtc = DateTimeOffset.UtcNow;
        if (!taskTracker.TryGetRollbackPlan(sourceTaskId, out var plan, out var failureReason))
        {
            return new GameServerAdminRobotTaskRollbackResultDto
            {
                Success = false,
                SourceTaskId = sourceTaskId ?? string.Empty,
                RequestedAtUtc = requestedAtUtc,
                Summary = failureReason,
                Message = failureReason,
                Reason = failureReason
            };
        }

        var taskId = BeginQueuedRobotControlTask(
            "业务回滚",
            "Rollback:" + plan.SourceTaskId,
            "来源任务: " + plan.SourceTaskId + "；回滚动作: " + plan.RollbackAction);
        taskTracker.SetPlan(
            taskId,
            Math.Max(1, plan.CharacterNames.Count),
            "业务回滚任务已排队，等待后台执行。",
            string.IsNullOrWhiteSpace(plan.Detail) ? plan.Summary : plan.Detail);
        bool accepted = EnqueueRobotControlWork(taskId, "业务回滚", "Rollback:" + plan.SourceTaskId, token => ExecuteRollbackTask(taskId, plan, token));
        if (accepted)
        {
            taskTracker.MarkRollbackRequested(plan.SourceTaskId, taskId, requestedBy, reason);
        }
        var summary = accepted
            ? "已提交业务回滚后台任务，任务 ID: " + taskId + "，来源任务: " + plan.SourceTaskId + "。"
            : BuildQueueRejectedSummary(taskId);
        return new GameServerAdminRobotTaskRollbackResultDto
        {
            Success = accepted,
            Accepted = accepted,
            SourceTaskId = plan.SourceTaskId,
            TaskId = taskId,
            TaskStatus = accepted ? "Queued" : "Rejected",
            RequestedAtUtc = requestedAtUtc,
            RollbackAction = plan.RollbackAction,
            RollbackTarget = plan.RollbackTarget,
            Summary = summary,
            Message = summary,
            Reason = string.IsNullOrWhiteSpace(reason) ? "运营请求执行业务回滚。" : reason.Trim()
        };
    }

    public GameServerAdminRobotStartResultDto StartConfiguredRobots(GameServerAdminRobotStartRequestDto request, CancellationToken cancellationToken = default)
    {
        var taskId = BeginRobotControlTask(
            "补足上线",
            "Start:" + (request?.Count ?? 0),
            "请求数量: " + (request?.Count ?? 0));
        return ExecuteStartConfiguredRobots(taskId, request, cancellationToken);
    }

    private GameServerAdminRobotStartResultDto ExecuteStartConfiguredRobots(string taskId, GameServerAdminRobotStartRequestDto request, CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "补足上线", "批量", "请求进入队列处理前已取消。"))
        {
            return new GameServerAdminRobotStartResultDto
            {
                Success = false,
                RequestedCount = request?.Count ?? 0,
                Summary = "假人补足上线请求已被中断。"
            };
        }

        if (M2Share.UserEngine == null)
        {
            CompleteRobotControlTask(taskId, "补足上线", "批量", false, "UserEngine 未初始化，无法启动假人。");
            return new GameServerAdminRobotStartResultDto
            {
                Success = false,
                Summary = "UserEngine 未初始化，无法启动假人。"
            };
        }

        if (request == null || request.Count <= 0)
        {
            CompleteRobotControlTask(taskId, "补足上线", "批量", false, "启动数量必须大于 0。");
            return new GameServerAdminRobotStartResultDto
            {
                Success = false,
                RequestedCount = request?.Count ?? 0,
                Summary = "启动数量必须大于 0。"
            };
        }

        taskTracker.SetPlan(taskId, EstimateStartPlanItemCount(request), "补足上线任务开始处理配置对象。", "请求数量: " + request.Count);
        var result = M2Share.UserEngine.RobotLifecycle.QueueConfiguredRobots(new RobotPlayerRuntimeStateOptionsAdapter(request).ToQueueOptions());
        var itemResults = result.Items.ToArray();
        RecordRobotControlTaskItems(taskId, "补足上线对象结果", itemResults);
        var rollbackNames = itemResults
            .Where(item => string.Equals(item.Result, "Queued", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.CharacterName)
            .Where(name => !string.IsNullOrWhiteSpace(name) && name != "-")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (rollbackNames.Length > 0)
        {
            taskTracker.SetRollbackPlan(
                taskId,
                "KickCharacters",
                "Start:" + request.Count,
                "可回滚本次补足上线新增的假人。",
                "回滚会按角色名停止本次加入队列或已经上线的假人: " + string.Join(", ", rollbackNames),
                string.Empty,
                rollbackNames);
        }

        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "补足上线",
            result.Success ? "Completed" : "Failed",
            "批量",
            result.GetSummary(),
            "请求数量: " + request.Count + "，已入队: " + result.QueuedCount + "，跳过: " + result.SkippedCount,
            source: "GameSvr",
            severity: result.Success ? (result.SkippedCount > 0 ? "警告" : "正常") : "错误",
            target: "Start:" + request.Count);
        CompleteRobotControlTask(
            taskId,
            "补足上线",
            "Start:" + request.Count,
            result.Success && result.QueuedCount > 0,
            result.GetSummary(),
            "请求数量: " + request.Count + "；已入队: " + result.QueuedCount + "；跳过: " + result.SkippedCount);
        return new GameServerAdminRobotStartResultDto
        {
            Success = result.Success && result.QueuedCount > 0,
            TaskId = taskId,
            TaskStatus = "Completed",
            RequestedCount = request.Count,
            ConfiguredCount = result.ConfiguredCount,
            QueuedCount = result.QueuedCount,
            SkippedCount = result.SkippedCount,
            DuplicateCount = result.DuplicateCount,
            ExistingOnlineCount = result.ExistingOnlineCount,
            MapInvalidCount = result.MapInvalidCount,
            LimitSkippedCount = result.LimitSkippedCount,
            Summary = result.GetSummary(),
            Message = result.GetSummary(),
            RollbackAction = rollbackNames.Length > 0 ? "KickCharacters" : string.Empty,
            RollbackSummary = rollbackNames.Length > 0 ? "可回滚本次补足上线新增的假人。" : string.Empty,
            Warnings = result.Warnings.ToArray(),
            Errors = result.Errors.ToArray(),
            Items = itemResults
        };
    }

    public GameServerAdminRobotKickResultDto Kick(string target, CancellationToken cancellationToken = default)
    {
        var taskId = BeginRobotControlTask(
            "停止假人",
            "Kick:" + (target ?? string.Empty),
            "请求目标: " + (target ?? string.Empty));
        return ExecuteKick(taskId, target, cancellationToken);
    }

    private GameServerAdminRobotKickResultDto ExecuteKick(string taskId, string target, CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (M2Share.UserEngine == null)
        {
            CompleteRobotControlTask(taskId, "停止假人", "Kick:" + (target ?? string.Empty), false, "UserEngine 未初始化，无法执行假人剔除。");
            return new GameServerAdminRobotKickResultDto
            {
                Success = false,
                Target = string.Empty,
                Message = "UserEngine 未初始化，无法执行假人剔除。"
            };
        }

        var normalizedTarget = (target ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTarget))
        {
            CompleteRobotControlTask(taskId, "停止假人", "Kick:" + (target ?? string.Empty), false, "目标不能为空。");
            return new GameServerAdminRobotKickResultDto
            {
                Success = false,
                Target = string.Empty,
                Message = "目标不能为空。"
            };
        }

        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "停止假人", normalizedTarget, "请求进入停止处理前已取消。"))
        {
            return new GameServerAdminRobotKickResultDto
            {
                Success = false,
                Target = normalizedTarget,
                Message = "假人停止请求已被中断。"
            };
        }

        var rollbackSnapshot = SaveRobotControlRollbackSnapshot(taskId, "停止假人", normalizedTarget);
        if (!rollbackSnapshot.Success)
        {
            var summary = "停止假人前保存业务回滚快照失败，已中止本次控制动作。";
            CompleteRobotControlTask(taskId, "停止假人", "Kick:" + normalizedTarget, false, summary, rollbackSnapshot.GetSummary());
            return new GameServerAdminRobotKickResultDto
            {
                Success = false,
                TaskId = taskId,
                TaskStatus = "Failed",
                Target = normalizedTarget,
                Message = summary,
                RollbackStateFilePath = rollbackSnapshot.StateFilePath
            };
        }

        if (IsAll(normalizedTarget))
        {
            var queuedNames = M2Share.UserEngine.SnapshotQueuedAICharacterNames();
            var activeNames = M2Share.UserEngine.SnapshotActiveAICharacterNames();
            taskTracker.SetPlan(taskId, queuedNames.Count + activeNames.Count, "停止全部假人任务开始逐对象处理。", "活动假人: " + activeNames.Count + "；待上线队列: " + queuedNames.Count);
            if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "停止假人", normalizedTarget, "已读取活动/队列快照，执行变更前请求被取消。"))
            {
                return new GameServerAdminRobotKickResultDto
                {
                    Success = false,
                    Target = normalizedTarget,
                    Message = "假人停止请求已被中断。"
                };
            }

            var queueAffected = M2Share.UserEngine.ClearQueuedAILogons();
            var activeAffected = M2Share.UserEngine.RequestKickAllAIPlayObjects();
            var items = new List<GameServerAdminRobotOperationItemResultDto>();
            items.AddRange(queuedNames.Select(name => CreateOperationItem(
                name,
                "Queue",
                "QueueRemoved",
                "已从假人待上线队列移除。")));
            items.AddRange(activeNames.Select(name => CreateOperationItem(
                name,
                    "Active",
                    "ActiveKickRequested",
                    "已请求停止活动假人。")));
            GameAdminRobotEventBuffer.Record(
                "服务端控制日志",
                "停止全部",
                activeAffected + queueAffected > 0 ? "Completed" : "Noop",
                "全部假人",
                "已请求剔除所有机器人玩家，活动假人: " + activeAffected + "，待上线队列: " + queueAffected + "。",
                "活动假人: " + string.Join(", ", activeNames) + "；待上线队列: " + string.Join(", ", queuedNames),
                source: "GameSvr",
                severity: activeAffected + queueAffected > 0 ? "警告" : "正常",
                target: "Kick:all");
            RecordRobotControlTaskItems(taskId, "停止全部对象结果", items);
            if (activeAffected + queueAffected > 0)
            {
                SetRestoreStateRollbackPlan(
                    taskId,
                    "Kick:all",
                    rollbackSnapshot,
                    "可回滚停止全部假人动作，恢复任务前活动与队列快照到待上线队列。");
            }

            CompleteRobotControlTask(
                taskId,
                "停止假人",
                "Kick:all",
                activeAffected + queueAffected > 0,
                "已请求剔除所有机器人玩家，活动假人: " + activeAffected + "，待上线队列: " + queueAffected + "。",
                "活动假人: " + string.Join(", ", activeNames) + "；待上线队列: " + string.Join(", ", queuedNames));
            return new GameServerAdminRobotKickResultDto
            {
                Success = activeAffected + queueAffected > 0,
                TaskId = taskId,
                TaskStatus = "Completed",
                Target = normalizedTarget,
                ActiveAffected = activeAffected,
                QueueAffected = queueAffected,
                Message = "已请求剔除所有机器人玩家，活动假人: " + activeAffected + "，待上线队列: " + queueAffected + "。",
                RollbackAction = activeAffected + queueAffected > 0 ? "RestoreState" : string.Empty,
                RollbackSummary = activeAffected + queueAffected > 0 ? "可回滚停止全部假人动作，恢复任务前活动与队列快照到待上线队列。" : string.Empty,
                RollbackStateFilePath = activeAffected + queueAffected > 0 ? rollbackSnapshot.StateFilePath : string.Empty,
                Items = items.ToArray()
            };
        }

        if (IsQueue(normalizedTarget))
        {
            var queuedNames = M2Share.UserEngine.SnapshotQueuedAICharacterNames();
            taskTracker.SetPlan(taskId, queuedNames.Count, "清空待上线队列任务开始逐对象处理。", "待上线队列: " + queuedNames.Count);
            if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "停止假人", normalizedTarget, "已读取待上线队列快照，清空队列前请求被取消。"))
            {
                return new GameServerAdminRobotKickResultDto
                {
                    Success = false,
                    Target = normalizedTarget,
                    Message = "假人清空队列请求已被中断。"
                };
            }

            var queueAffected = M2Share.UserEngine.ClearQueuedAILogons();
            GameAdminRobotEventBuffer.Record(
                "服务端控制日志",
                "清空待上线队列",
                queueAffected > 0 ? "Completed" : "Noop",
                "待上线队列",
                queueAffected > 0
                    ? "已清空机器人玩家待上线队列: " + queueAffected + "。"
                    : "当前没有待上线机器人队列。",
                "待上线队列: " + string.Join(", ", queuedNames),
                source: "GameSvr",
                severity: queueAffected > 0 ? "警告" : "正常",
                target: "Kick:queue");
            var queueItemResults = queuedNames
                .Select(name => CreateOperationItem(
                    name,
                    "Queue",
                    "QueueRemoved",
                    "已从假人待上线队列移除。"))
                .ToArray();
            RecordRobotControlTaskItems(taskId, "清空队列对象结果", queueItemResults);
            if (queueAffected > 0)
            {
                SetRestoreStateRollbackPlan(
                    taskId,
                    "Kick:queue",
                    rollbackSnapshot,
                    "可回滚清空待上线队列动作，恢复任务前队列快照。");
            }

            CompleteRobotControlTask(
                taskId,
                "停止假人",
                "Kick:queue",
                queueAffected > 0,
                queueAffected > 0
                    ? "已清空机器人玩家待上线队列 " + queueAffected + "。"
                    : "当前没有待上线机器人玩家队列。",
                "待上线队列: " + string.Join(", ", queuedNames));
            return new GameServerAdminRobotKickResultDto
            {
                Success = queueAffected > 0,
                TaskId = taskId,
                TaskStatus = "Completed",
                Target = normalizedTarget,
                ActiveAffected = 0,
                QueueAffected = queueAffected,
                Message = queueAffected > 0
                    ? "已清空机器人玩家待上线队列: " + queueAffected + "。"
                    : "当前没有待上线机器人队列。",
                RollbackAction = queueAffected > 0 ? "RestoreState" : string.Empty,
                RollbackSummary = queueAffected > 0 ? "可回滚清空待上线队列动作，恢复任务前队列快照。" : string.Empty,
                RollbackStateFilePath = queueAffected > 0 ? rollbackSnapshot.StateFilePath : string.Empty,
                Items = queuedNames
                    .Select(name => CreateOperationItem(
                        name,
                        "Queue",
                        "QueueRemoved",
                        "已从假人待上线队列移除。"))
                    .ToArray()
            };
        }

        var queuedMatches = M2Share.UserEngine.SnapshotQueuedAICharacterNames()
            .Where(name => string.Equals(name, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var activeMatches = M2Share.UserEngine.SnapshotActiveAICharacterNames()
            .Where(name => string.Equals(name, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        taskTracker.SetPlan(taskId, Math.Max(1, queuedMatches.Length + activeMatches.Length), "停止单个假人任务开始逐对象处理。", "目标: " + normalizedTarget);
        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "停止假人", normalizedTarget, "已读取目标快照，执行单个停止前请求被取消。"))
        {
            return new GameServerAdminRobotKickResultDto
            {
                Success = false,
                Target = normalizedTarget,
                Message = "假人停止请求已被中断。"
            };
        }

        var removedQueued = M2Share.UserEngine.RemoveQueuedAILogon(normalizedTarget);
        var kickedActive = M2Share.UserEngine.RequestKickAIPlayObject(normalizedTarget) ? 1 : 0;
        var itemResults = new List<GameServerAdminRobotOperationItemResultDto>();
        itemResults.AddRange(queuedMatches.Take(Math.Max(0, removedQueued)).Select(name => CreateOperationItem(
            name,
            "Queue",
            "QueueRemoved",
            "已从假人待上线队列移除。")));
        itemResults.AddRange(activeMatches.Take(Math.Max(0, kickedActive)).Select(name => CreateOperationItem(
            name,
            "Active",
            "ActiveKickRequested",
            "已请求停止活动假人。")));
        if (removedQueued + kickedActive == 0)
        {
            itemResults.Add(CreateOperationItem(
                normalizedTarget,
                "Control",
                "NotFound",
                "未找到匹配的活动假人或待上线队列角色。"));
        }

        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "停止单个",
            removedQueued + kickedActive > 0 ? "Completed" : "NotFound",
            normalizedTarget,
            removedQueued + kickedActive > 0
                ? "已请求剔除机器人玩家 " + normalizedTarget + "，活动假人: " + kickedActive + "，待上线队列: " + removedQueued + "。"
                : "未找到机器人玩家或待上线队列角色: " + normalizedTarget,
            "活动影响: " + kickedActive + "，队列影响: " + removedQueued,
            source: "GameSvr",
            severity: removedQueued + kickedActive > 0 ? "警告" : "错误",
            target: "Kick:" + normalizedTarget);
        RecordRobotControlTaskItems(taskId, "停止单个对象结果", itemResults);
        if (removedQueued + kickedActive > 0)
        {
            SetRestoreStateRollbackPlan(
                taskId,
                "Kick:" + normalizedTarget,
                rollbackSnapshot,
                "可回滚停止单个假人动作，恢复任务前目标快照到待上线队列。");
        }

        CompleteRobotControlTask(
            taskId,
            "停止假人",
            "Kick:" + normalizedTarget,
            removedQueued + kickedActive > 0,
            removedQueued + kickedActive > 0
                ? "已请求剔除机器人玩家 " + normalizedTarget + "，活动假人: " + kickedActive + "，待上线队列: " + removedQueued + "。"
                : "未找到机器人玩家或待上线队列角色: " + normalizedTarget,
            "活动影响: " + kickedActive + "；队列影响: " + removedQueued);

        return new GameServerAdminRobotKickResultDto
        {
            Success = removedQueued + kickedActive > 0,
            TaskId = taskId,
            TaskStatus = "Completed",
            Target = normalizedTarget,
            ActiveAffected = kickedActive,
            QueueAffected = removedQueued,
            Message = removedQueued + kickedActive > 0
                ? "已请求剔除机器人玩家 " + normalizedTarget + "，活动假人: " + kickedActive + "，待上线队列: " + removedQueued + "。"
                : "未找到机器人玩家或待上线队列角色: " + normalizedTarget,
            RollbackAction = removedQueued + kickedActive > 0 ? "RestoreState" : string.Empty,
            RollbackSummary = removedQueued + kickedActive > 0 ? "可回滚停止单个假人动作，恢复任务前目标快照到待上线队列。" : string.Empty,
            RollbackStateFilePath = removedQueued + kickedActive > 0 ? rollbackSnapshot.StateFilePath : string.Empty,
            Items = itemResults.ToArray()
        };
    }

    public GameServerAdminRobotConfigReloadResultDto ReloadConfigs(string target, CancellationToken cancellationToken = default)
    {
        var taskId = BeginRobotControlTask(
            "重载配置",
            "ReloadConfig:" + (target ?? string.Empty),
            "请求目标: " + (target ?? string.Empty));
        return ExecuteReloadConfigs(taskId, target, cancellationToken);
    }

    private GameServerAdminRobotConfigReloadResultDto ExecuteReloadConfigs(string taskId, string target, CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (M2Share.UserEngine == null)
        {
            CompleteRobotControlTask(taskId, "重载配置", "ReloadConfig:" + (target ?? string.Empty), false, "UserEngine 未初始化，无法重载活动假人配置。");
            return new GameServerAdminRobotConfigReloadResultDto
            {
                Success = false,
                Target = string.Empty,
                Summary = "UserEngine 未初始化，无法重载活动假人配置。"
            };
        }

        var normalizedTarget = (target ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedTarget))
        {
            CompleteRobotControlTask(taskId, "重载配置", "ReloadConfig:" + (target ?? string.Empty), false, "目标不能为空。");
            return new GameServerAdminRobotConfigReloadResultDto
            {
                Success = false,
                Target = string.Empty,
                Summary = "目标不能为空。"
            };
        }

        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "重载配置", normalizedTarget, "执行配置重载前请求被取消。"))
        {
            return new GameServerAdminRobotConfigReloadResultDto
            {
                Success = false,
                Target = normalizedTarget,
                Summary = "假人配置重载请求已被中断。"
            };
        }

        taskTracker.SetPlan(taskId, EstimateReloadPlanItemCount(normalizedTarget), "重载配置任务开始逐对象处理。", "目标: " + normalizedTarget);
        var result = M2Share.UserEngine.ReloadActiveAIObjectConfigs(IsAll(normalizedTarget) ? null : normalizedTarget);
        var itemResults = result.Items.ToArray();
        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "重载配置",
            result.Total > 0 && result.Failed == 0 ? "Completed" : "Failed",
            string.IsNullOrWhiteSpace(result.TargetName) ? "全部假人" : result.TargetName,
            result.Total == 0
                ? "未找到可重载配置的活动假人: " + normalizedTarget
                : result.GetSummary(),
            "成功: " + result.Succeeded + "，失败: " + result.Failed + "，保留旧配置: " + result.KeptPrevious + "，Ghost 跳过: " + result.SkippedGhost,
            source: "GameSvr",
            severity: result.Failed > 0 ? "错误" : (result.KeptPrevious + result.SkippedGhost > 0 ? "警告" : "正常"),
            target: "ReloadConfig:" + normalizedTarget);
        RecordRobotControlTaskItems(taskId, "重载配置对象结果", itemResults);
        CompleteRobotControlTask(
            taskId,
            "重载配置",
            "ReloadConfig:" + normalizedTarget,
            result.Total > 0 && result.Failed == 0,
            result.Total == 0
                ? "未找到可重载配置的活动假人: " + normalizedTarget
                : result.GetSummary(),
            "成功: " + result.Succeeded + "；失败: " + result.Failed + "；保留旧配置: " + result.KeptPrevious + "；Ghost 跳过: " + result.SkippedGhost);
        return new GameServerAdminRobotConfigReloadResultDto
        {
            Success = result.Total > 0 && result.Failed == 0,
            TaskId = taskId,
            TaskStatus = "Completed",
            Target = normalizedTarget,
            Total = result.Total,
            Succeeded = result.Succeeded,
            Failed = result.Failed,
            KeptPrevious = result.KeptPrevious,
            SkippedGhost = result.SkippedGhost,
            Summary = result.Total == 0
                ? "未找到可重载配置的活动假人: " + normalizedTarget
                : result.GetSummary(),
            Message = result.Total == 0
                ? "未找到可重载配置的活动假人: " + normalizedTarget
                : result.GetSummary(),
            RollbackSummary = "配置重载不会自动改写配置文件；如结果异常，请按任务逐对象结果重新重载或从配置备份恢复。",
            Messages = result.Messages.ToArray(),
            Items = itemResults
        };
    }

    public GameServerAdminRobotStateSnapshotResultDto SaveRuntimeStateSnapshot(CancellationToken cancellationToken = default)
    {
        var taskId = BeginRobotControlTask(
            "保存运行态",
            "StateSnapshot",
            "请求保存当前假人运行态快照。");
        return ExecuteSaveRuntimeStateSnapshot(taskId, cancellationToken);
    }

    private GameServerAdminRobotStateSnapshotResultDto ExecuteSaveRuntimeStateSnapshot(string taskId, CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (M2Share.UserEngine == null)
        {
            CompleteRobotControlTask(taskId, "保存运行态", "StateSnapshot", false, "UserEngine 未初始化，无法保存假人运行态快照。");
            return new GameServerAdminRobotStateSnapshotResultDto
            {
                Success = false,
                Summary = "UserEngine 未初始化，无法保存假人运行态快照。"
            };
        }

        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "保存运行态", "StateSnapshot", "执行运行态快照保存前请求被取消。"))
        {
            return new GameServerAdminRobotStateSnapshotResultDto
            {
                Success = false,
                Summary = "假人运行态保存请求已被中断。"
            };
        }

        taskTracker.SetPlan(taskId, EstimateAllRobotPlanItemCount(), "保存运行态任务开始采集对象。", "目标: 当前活动假人与待上线队列。");
        var result = M2Share.UserEngine.FlushAIRuntimeStateSnapshot(force: true) ?? new RobotPlayerRuntimeStateResult
        {
            StateFilePath = RobotLifecycleService.ResolveDefaultRuntimeStateFilePath()
        };
        var itemResults = result.Items.ToArray();
        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "保存运行态",
            result.Success ? "Completed" : "Failed",
            "运行态快照",
            result.GetSummary(),
            "文件: " + result.StateFilePath,
            source: "GameSvr",
            severity: result.Success ? (result.Warnings.Count > 0 ? "警告" : "正常") : "错误",
            target: "StateSnapshot");
        RecordRobotControlTaskItems(taskId, "保存运行态对象结果", itemResults);
        CompleteRobotControlTask(
            taskId,
            "保存运行态",
            "StateSnapshot",
            result.Success,
            result.GetSummary(),
            "文件: " + result.StateFilePath + "；活动快照: " + result.CapturedActiveCount + "；队列快照: " + result.CapturedQueuedCount);
        return new GameServerAdminRobotStateSnapshotResultDto
        {
            Success = result.Success,
            TaskId = taskId,
            TaskStatus = "Completed",
            StateFilePath = result.StateFilePath,
            CapturedActiveCount = result.CapturedActiveCount,
            CapturedQueuedCount = result.CapturedQueuedCount,
            Summary = result.GetSummary(),
            Message = result.GetSummary(),
            Warnings = result.Warnings.ToArray(),
            Errors = result.Errors.ToArray(),
            Items = itemResults
        };
    }

    public GameServerAdminRobotStateRestoreResultDto RestoreRuntimeStateSnapshot(GameServerAdminRobotStateRestoreRequestDto request = null, CancellationToken cancellationToken = default)
    {
        var taskId = BeginRobotControlTask(
            "恢复运行态",
            "StateRestore",
            "请求恢复最近假人运行态快照。");
        return ExecuteRestoreRuntimeStateSnapshot(taskId, request, cancellationToken);
    }

    private GameServerAdminRobotStateRestoreResultDto ExecuteRestoreRuntimeStateSnapshot(string taskId, GameServerAdminRobotStateRestoreRequestDto request, CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (M2Share.UserEngine == null)
        {
            CompleteRobotControlTask(taskId, "恢复运行态", "StateRestore", false, "UserEngine 未初始化，无法恢复假人运行态快照。");
            return new GameServerAdminRobotStateRestoreResultDto
            {
                Success = false,
                Summary = "UserEngine 未初始化，无法恢复假人运行态快照。"
            };
        }

        request ??= new GameServerAdminRobotStateRestoreRequestDto();
        if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "恢复运行态", "StateRestore", "执行运行态恢复前请求被取消。"))
        {
            return new GameServerAdminRobotStateRestoreResultDto
            {
                Success = false,
                Summary = "假人运行态恢复请求已被中断。"
            };
        }

        string stateFilePath;
        try
        {
            stateFilePath = ResolveRequestedStateFilePath(request.StateFilePath);
        }
        catch (InvalidOperationException ex)
        {
            CompleteRobotControlTask(taskId, "恢复运行态", "StateRestore", false, ex.Message);
            return new GameServerAdminRobotStateRestoreResultDto
            {
                Success = false,
                TaskId = taskId,
                TaskStatus = "Failed",
                StateFilePath = request.StateFilePath ?? string.Empty,
                Summary = ex.Message,
                Message = ex.Message
            };
        }

        taskTracker.SetPlan(taskId, EstimateRestorePlanItemCount(request), "恢复运行态任务开始逐对象处理。", "目标文件: " + stateFilePath);
        var result = M2Share.UserEngine.RobotLifecycle.RestoreRuntimeState(
            filePath: stateFilePath,
            options: new RobotPlayerRuntimeStateOptions
            {
                StartAiThread = request.StartAiThread,
                RequireMapExists = request.RequireMapExists,
                ValidateMapCoordinates = request.ValidateMapCoordinates,
                SkipExistingOnlineCharacters = request.SkipExistingOnlineCharacters
            });
        var itemResults = result.Items.ToArray();
        var rollbackNames = itemResults
            .Where(item => string.Equals(item.Result, "Queued", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.CharacterName)
            .Where(name => !string.IsNullOrWhiteSpace(name) && name != "-")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "恢复运行态",
            result.Success ? "Completed" : "Failed",
            "运行态快照",
            result.GetSummary(),
            "文件: " + result.StateFilePath + "，恢复入队: " + result.QueuedCount + "，跳过: " + result.SkippedCount,
            source: "GameSvr",
            severity: result.Success ? (result.SkippedCount > 0 || result.Warnings.Count > 0 ? "警告" : "正常") : "错误",
            target: "StateRestore");
        RecordRobotControlTaskItems(taskId, "恢复运行态对象结果", itemResults);
        if (rollbackNames.Length > 0)
        {
            taskTracker.SetRollbackPlan(
                taskId,
                "KickCharacters",
                "StateRestore",
                "可回滚本次恢复运行态新增的假人队列。",
                "回滚会按角色名停止本次恢复加入队列或已经上线的假人: " + string.Join(", ", rollbackNames),
                string.Empty,
                rollbackNames);
        }

        CompleteRobotControlTask(
            taskId,
            "恢复运行态",
            "StateRestore",
            result.Success,
            result.GetSummary(),
            "文件: " + result.StateFilePath + "；恢复入队: " + result.QueuedCount + "；跳过: " + result.SkippedCount);
        return new GameServerAdminRobotStateRestoreResultDto
        {
            Success = result.Success,
            TaskId = taskId,
            TaskStatus = "Completed",
            StateFilePath = result.StateFilePath,
            StateFileExists = result.StateFileExists,
            FileEntryCount = result.FileEntryCount,
            QueuedCount = result.QueuedCount,
            SkippedCount = result.SkippedCount,
            DuplicateCount = result.DuplicateCount,
            ExistingOnlineCount = result.ExistingOnlineCount,
            MapInvalidCount = result.MapInvalidCount,
            Summary = result.GetSummary(),
            Message = result.GetSummary(),
            RollbackAction = rollbackNames.Length > 0 ? "KickCharacters" : string.Empty,
            RollbackSummary = rollbackNames.Length > 0 ? "可回滚本次恢复运行态新增的假人队列。" : string.Empty,
            Warnings = result.Warnings.ToArray(),
            Errors = result.Errors.ToArray(),
            Items = itemResults
        };
    }

    private bool EnqueueRobotControlWork(
        string taskId,
        string action,
        string target,
        Func<CancellationToken, object> execute)
    {
        if (!queuedTasks.TryWrite(new QueuedRobotControlWorkItem(taskId, action, target, execute)))
        {
            taskTracker.Complete(
                taskId,
                false,
                BuildQueueRejectedSummary(taskId),
                "capacity=" + RobotControlQueueCapacity);
            return false;
        }
        if (Interlocked.Exchange(ref queuedTaskWorkerStarted, 1) == 0)
        {
            _ = Task.Run(ProcessQueuedRobotControlTasksAsync);
        }
        return true;
    }

    private async Task ProcessQueuedRobotControlTasksAsync()
    {
        while (true)
        {
            if (!await queuedTasks.WaitToReadAsync().ConfigureAwait(false))
            {
                return;
            }
            while (queuedTasks.TryRead(out var item))
            {
                try
                {
                    taskTracker.MarkRunning(
                        item.TaskId,
                        "后台队列已开始执行假人控制任务。",
                        "动作: " + item.Action + "；目标: " + item.Target + "；剩余排队: " + queuedTasks.PendingCount);
                    item.Execute(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    taskTracker.Complete(item.TaskId, false, "后台队列执行假人控制任务异常: " + ex.Message, ex.ToString());
                    RecordRobotControlTaskEvent(
                        item.TaskId,
                        item.Action,
                        "QueueWorkerException",
                        item.Target,
                        "后台队列执行假人控制任务异常。",
                        ex.Message,
                        "错误",
                        trackStep: false);
                }
            }
        }
    }

    private static string BuildQueueRejectedSummary(string taskId) =>
        "假人控制后台队列达到硬容量 " + RobotControlQueueCapacity + "，任务已拒绝。任务 ID: " + taskId + "。";

    private GameServerAdminRobotTaskRollbackResultDto ExecuteRollbackTask(
        string taskId,
        GameAdminRobotTaskRollbackPlan plan,
        CancellationToken cancellationToken)
    {
        if (plan == null)
        {
            const string summary = "业务回滚计划为空，无法执行。";
            CompleteRobotControlTask(taskId, "业务回滚", "Rollback", false, summary);
            return new GameServerAdminRobotTaskRollbackResultDto
            {
                Success = false,
                TaskId = taskId,
                TaskStatus = "Failed",
                Summary = summary,
                Message = summary,
                Reason = summary
            };
        }

        if (string.Equals(plan.RollbackAction, "RestoreState", StringComparison.OrdinalIgnoreCase))
        {
            var restore = ExecuteRestoreRuntimeStateSnapshot(
                taskId,
                new GameServerAdminRobotStateRestoreRequestDto
                {
                    StateFilePath = plan.StateFilePath,
                    StartAiThread = true,
                    RequireMapExists = true,
                    ValidateMapCoordinates = true,
                    SkipExistingOnlineCharacters = true
                },
                cancellationToken);
            var summary = restore.Success
                ? "业务回滚已提交运行态恢复，来源任务: " + plan.SourceTaskId + "。"
                : "业务回滚执行失败，来源任务: " + plan.SourceTaskId + "；" + restore.Summary;
            return new GameServerAdminRobotTaskRollbackResultDto
            {
                Success = restore.Success,
                Accepted = false,
                SourceTaskId = plan.SourceTaskId,
                TaskId = taskId,
                TaskStatus = restore.Success ? "Completed" : "Failed",
                RequestedAtUtc = DateTimeOffset.UtcNow,
                RollbackAction = plan.RollbackAction,
                RollbackTarget = plan.RollbackTarget,
                Summary = summary,
                Message = summary,
                Reason = restore.Summary
            };
        }

        if (string.Equals(plan.RollbackAction, "KickCharacters", StringComparison.OrdinalIgnoreCase))
        {
            return ExecuteRollbackKickCharacters(taskId, plan, cancellationToken);
        }

        var unsupported = "不支持的假人业务回滚动作: " + plan.RollbackAction;
        CompleteRobotControlTask(taskId, "业务回滚", "Rollback:" + plan.SourceTaskId, false, unsupported, plan.Detail);
        return new GameServerAdminRobotTaskRollbackResultDto
        {
            Success = false,
            SourceTaskId = plan.SourceTaskId,
            TaskId = taskId,
            TaskStatus = "Failed",
            RequestedAtUtc = DateTimeOffset.UtcNow,
            RollbackAction = plan.RollbackAction,
            RollbackTarget = plan.RollbackTarget,
            Summary = unsupported,
            Message = unsupported,
            Reason = unsupported
        };
    }

    private GameServerAdminRobotTaskRollbackResultDto ExecuteRollbackKickCharacters(
        string taskId,
        GameAdminRobotTaskRollbackPlan plan,
        CancellationToken cancellationToken)
    {
        using var taskCancellation = taskTracker.CreateLinkedCancellationTokenSource(taskId, cancellationToken);
        var controlCancellationToken = taskCancellation.Token;
        if (M2Share.UserEngine == null)
        {
            const string userEngineMissingSummary = "UserEngine 未初始化，无法执行假人业务回滚。";
            CompleteRobotControlTask(taskId, "业务回滚", "Rollback:" + plan.SourceTaskId, false, userEngineMissingSummary);
            return new GameServerAdminRobotTaskRollbackResultDto
            {
                Success = false,
                SourceTaskId = plan.SourceTaskId,
                TaskId = taskId,
                TaskStatus = "Failed",
                RequestedAtUtc = DateTimeOffset.UtcNow,
                RollbackAction = plan.RollbackAction,
                RollbackTarget = plan.RollbackTarget,
                Summary = userEngineMissingSummary,
                Message = userEngineMissingSummary,
                Reason = userEngineMissingSummary
            };
        }

        var names = (plan.CharacterNames ?? Array.Empty<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        taskTracker.SetPlan(taskId, Math.Max(1, names.Length), "业务回滚开始按角色停止本批假人。", "角色数: " + names.Length);
        if (names.Length == 0)
        {
            const string emptyPlanSummary = "业务回滚计划没有可停止的假人角色。";
            CompleteRobotControlTask(taskId, "业务回滚", "Rollback", false, emptyPlanSummary, plan.Detail);
            return new GameServerAdminRobotTaskRollbackResultDto
            {
                Success = false,
                SourceTaskId = plan.SourceTaskId,
                TaskId = taskId,
                TaskStatus = "Failed",
                RequestedAtUtc = DateTimeOffset.UtcNow,
                RollbackAction = plan.RollbackAction,
                RollbackTarget = plan.RollbackTarget,
                Summary = emptyPlanSummary,
                Message = emptyPlanSummary,
                Reason = emptyPlanSummary
            };
        }

        var itemResults = new List<GameServerAdminRobotOperationItemResultDto>();
        var affected = 0;
        foreach (var name in names)
        {
            if (RecordRobotControlTaskInterrupted(controlCancellationToken, taskId, "业务回滚", name, "业务回滚逐对象停止前检测到取消。"))
            {
                return new GameServerAdminRobotTaskRollbackResultDto
                {
                    Success = false,
                    SourceTaskId = plan.SourceTaskId,
                    TaskId = taskId,
                    TaskStatus = "Interrupted",
                    RequestedAtUtc = DateTimeOffset.UtcNow,
                    RollbackAction = plan.RollbackAction,
                    RollbackTarget = plan.RollbackTarget,
                    Summary = "业务回滚已被中断。",
                    Message = "业务回滚已被中断。",
                    Reason = "业务回滚已被中断。"
                };
            }

            var removedQueued = M2Share.UserEngine.RemoveQueuedAILogon(name);
            var kickedActive = M2Share.UserEngine.RequestKickAIPlayObject(name) ? 1 : 0;
            affected += removedQueued + kickedActive;
            var resultName = removedQueued + kickedActive > 0 ? "RollbackKickRequested" : "RollbackNotFound";
            itemResults.Add(CreateOperationItem(
                name,
                "Rollback",
                resultName,
                "业务回滚停止假人，队列影响: " + removedQueued + "，活动影响: " + kickedActive + "。"));
        }

        RecordRobotControlTaskItems(taskId, "业务回滚逐对象结果", itemResults);
        var summary = "业务回滚已按角色停止本批假人，角色数: " + names.Length + "，影响对象: " + affected + "。";
        GameAdminRobotEventBuffer.Record(
            "服务端控制日志",
            "业务回滚",
            affected > 0 ? "Completed" : "Noop",
            plan.RollbackTarget,
            summary,
            "来源任务: " + plan.SourceTaskId + "；角色: " + string.Join(", ", names),
            source: "GameSvr",
            severity: affected > 0 ? "警告" : "正常",
            target: "Rollback:" + plan.SourceTaskId);
        CompleteRobotControlTask(taskId, "业务回滚", "Rollback:" + plan.SourceTaskId, true, summary, plan.Detail);
        return new GameServerAdminRobotTaskRollbackResultDto
        {
            Success = true,
            SourceTaskId = plan.SourceTaskId,
            TaskId = taskId,
            TaskStatus = "Completed",
            RequestedAtUtc = DateTimeOffset.UtcNow,
            RollbackAction = plan.RollbackAction,
            RollbackTarget = plan.RollbackTarget,
            Summary = summary,
            Message = summary,
            Reason = summary
        };
    }

    private string BeginRobotControlTask(string action, string target, string detail)
    {
        var taskId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "-" + Guid.NewGuid().ToString("N")[..8];
        taskTracker.Begin(taskId, action, target, detail);
        RecordRobotControlTaskEvent(
            taskId,
            action,
            "Started",
            string.IsNullOrWhiteSpace(target) ? "批量" : target,
            "GameSvr 已接收假人控制请求。",
            detail,
            trackStep: false);
        return taskId;
    }

    private string BeginQueuedRobotControlTask(string action, string target, string detail)
    {
        var taskId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "-" + Guid.NewGuid().ToString("N")[..8];
        taskTracker.BeginQueued(taskId, action, target, detail);
        RecordRobotControlTaskEvent(
            taskId,
            action,
            "Queued",
            string.IsNullOrWhiteSpace(target) ? "批量" : target,
            "GameSvr 已将假人控制请求加入后台队列。",
            detail,
            trackStep: false);
        return taskId;
    }

    private static string BuildAcceptedSummary(string taskId, string action)
    {
        return action + "已加入 GameSvr 后台任务队列，任务 ID: " + taskId + "。";
    }

    private int EstimateStartPlanItemCount(GameServerAdminRobotStartRequestDto request)
    {
        var configuredCount = M2Share.g_AutoLoginList?.Count ?? 0;
        var requestedCount = Math.Max(0, request?.Count ?? 0);
        return Math.Max(1, configuredCount > 0 ? Math.Max(configuredCount, requestedCount) : requestedCount);
    }

    private int EstimateKickPlanItemCount(string target)
    {
        if (M2Share.UserEngine == null)
        {
            return 1;
        }

        var normalizedTarget = (target ?? string.Empty).Trim();
        if (IsAll(normalizedTarget))
        {
            return Math.Max(1, M2Share.UserEngine.AILogonQueueCount + M2Share.UserEngine.AIPlayObjectCount);
        }

        if (IsQueue(normalizedTarget))
        {
            return Math.Max(1, M2Share.UserEngine.AILogonQueueCount);
        }

        return 1;
    }

    private int EstimateReloadPlanItemCount(string target)
    {
        if (M2Share.UserEngine == null)
        {
            return 1;
        }

        return IsAll((target ?? string.Empty).Trim())
            ? Math.Max(1, M2Share.UserEngine.AIPlayObjectCount)
            : 1;
    }

    private int EstimateAllRobotPlanItemCount()
    {
        return M2Share.UserEngine == null
            ? 1
            : Math.Max(1, M2Share.UserEngine.AILogonQueueCount + M2Share.UserEngine.AIPlayObjectCount);
    }

    private int EstimateRestorePlanItemCount(GameServerAdminRobotStateRestoreRequestDto request)
    {
        try
        {
            var stateFilePath = ResolveRequestedStateFilePath(request?.StateFilePath);
            if (!File.Exists(stateFilePath))
            {
                return 1;
            }

            var text = File.ReadAllText(stateFilePath);
            return Math.Max(1, text.Split(new[] { "\"CharacterName\"" }, StringSplitOptions.None).Length - 1);
        }
        catch
        {
            return 1;
        }
    }

    private static string ResolveDisplayStateFilePath(string stateFilePath)
    {
        return string.IsNullOrWhiteSpace(stateFilePath)
            ? RobotLifecycleService.ResolveDefaultRuntimeStateFilePath()
            : Path.GetFullPath(stateFilePath);
    }

    private static string ResolveRestoreTargetSummary(GameServerAdminRobotStateRestoreRequestDto request)
    {
        return string.IsNullOrWhiteSpace(request?.StateFilePath)
            ? "最近运行态快照"
            : request.StateFilePath.Trim();
    }

    private static string ResolveRequestedStateFilePath(string stateFilePath)
    {
        if (string.IsNullOrWhiteSpace(stateFilePath))
        {
            return RobotLifecycleService.ResolveDefaultRuntimeStateFilePath();
        }

        var fullPath = Path.GetFullPath(stateFilePath);
        var defaultPath = Path.GetFullPath(RobotLifecycleService.ResolveDefaultRuntimeStateFilePath());
        var runtimeStateDirectory = Path.GetFullPath(Path.GetDirectoryName(defaultPath) ?? AppContext.BaseDirectory);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(fullPath, defaultPath, comparison)
            || fullPath.StartsWith(runtimeStateDirectory + Path.DirectorySeparatorChar, comparison)
            || fullPath.StartsWith(runtimeStateDirectory + Path.AltDirectorySeparatorChar, comparison))
        {
            return fullPath;
        }

        throw new InvalidOperationException("只允许恢复 CSharpRuntimeState 目录下的假人运行态文件。");
    }

    private RobotPlayerRuntimeStateResult SaveRobotControlRollbackSnapshot(string taskId, string action, string target)
    {
        var filePath = ResolveRollbackStateFilePath(taskId);
        var result = M2Share.UserEngine.RobotLifecycle.SaveRuntimeState(filePath);
        RecordRobotControlTaskEvent(
            taskId,
            action,
            result.Success ? "RollbackSnapshotSaved" : "RollbackSnapshotFailed",
            string.IsNullOrWhiteSpace(target) ? "批量" : target,
            result.Success ? "已保存业务回滚专用运行态快照。" : "业务回滚专用运行态快照保存失败。",
            result.GetSummary(),
            result.Success ? (result.Warnings.Count > 0 ? "警告" : "正常") : "错误");
        return result;
    }

    private void SetRestoreStateRollbackPlan(
        string taskId,
        string rollbackTarget,
        RobotPlayerRuntimeStateResult rollbackSnapshot,
        string summary)
    {
        taskTracker.SetRollbackPlan(
            taskId,
            "RestoreState",
            rollbackTarget,
            summary,
            "回滚将读取任务前专用快照并恢复到待上线队列；文件: " + rollbackSnapshot.StateFilePath,
            rollbackSnapshot.StateFilePath,
            Array.Empty<string>());
    }

    private static string ResolveRollbackStateFilePath(string taskId)
    {
        var defaultPath = RobotLifecycleService.ResolveDefaultRuntimeStateFilePath();
        var runtimeStateDirectory = Path.GetDirectoryName(defaultPath) ?? AppContext.BaseDirectory;
        var rollbackDirectory = Path.Combine(runtimeStateDirectory, "RobotControlRollback");
        var safeTaskId = new string((taskId ?? string.Empty)
            .Select(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_')
            .ToArray());
        if (string.IsNullOrWhiteSpace(safeTaskId))
        {
            safeTaskId = Guid.NewGuid().ToString("N");
        }

        return Path.Combine(rollbackDirectory, "robot-control-" + safeTaskId + ".json");
    }

    private void CompleteRobotControlTask(string taskId, string action, string target, bool success, string summary, string detail = "")
    {
        taskTracker.Complete(taskId, success, summary, detail);
        RecordRobotControlTaskEvent(
            taskId,
            action,
            success ? "Completed" : "Failed",
            string.IsNullOrWhiteSpace(target) ? "批量" : target,
            summary,
            detail,
            success ? "正常" : "错误",
            trackStep: false);
    }

    private bool RecordRobotControlTaskInterrupted(
        CancellationToken cancellationToken,
        string taskId,
        string action,
        string target,
        string detail)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        taskTracker.Interrupt(taskId, "GameSvr 检测到假人控制请求已被客户端中断。", detail);
        RecordRobotControlTaskEvent(
            taskId,
            action,
            "Interrupted",
            string.IsNullOrWhiteSpace(target) ? "批量" : target,
            "GameSvr 检测到假人控制请求已被客户端中断。",
            detail,
            "警告",
            trackStep: false);
        return true;
    }

    private void RecordRobotControlTaskItems(
        string taskId,
        string action,
        IReadOnlyList<GameServerAdminRobotOperationItemResultDto> items)
    {
        if (items == null || items.Count == 0)
        {
            return;
        }

        const int maxItemEvents = 200;
        foreach (var item in items.Take(maxItemEvents))
        {
            RecordRobotControlTaskEvent(
                taskId,
                action,
                string.IsNullOrWhiteSpace(item.Result) ? "Item" : item.Result,
                item.CharacterName,
                "GameSvr 已产生假人控制逐对象结果。",
                "来源: " + item.Source
                    + "；结果: " + item.Result
                    + "；地图: " + item.MapName
                    + "；配置: " + item.ConfigFileName
                    + "；说明: " + item.Detail,
                ResolveTaskItemSeverity(item),
                countAsItem: true);
        }

        if (items.Count > maxItemEvents)
        {
            RecordRobotControlTaskEvent(
                taskId,
                action,
                "ItemEventsTruncated",
                "批量",
                "假人控制逐对象事件超过单次记录上限，已截断。",
                "总对象数: " + items.Count + "，已记录: " + maxItemEvents,
                "警告");
        }
    }

    private void RecordRobotControlTaskEvent(
        string taskId,
        string stage,
        string category,
        string characterName,
        string summary,
        string detail,
        string severity = "正常",
        bool countAsItem = false,
        bool trackStep = true)
    {
        if (trackStep)
        {
            taskTracker.RecordStep(taskId, category, characterName, summary, detail, severity, countAsItem);
        }

        GameAdminRobotEventBuffer.Record(
            "服务端任务事件",
            stage,
            category,
            characterName,
            summary,
            "任务ID: " + taskId + "；" + (detail ?? string.Empty),
            source: "GameSvr",
            severity: severity,
            target: "RobotControlTask:" + taskId);
    }

    private static string ResolveTaskItemSeverity(GameServerAdminRobotOperationItemResultDto item)
    {
        var text = string.Join(" ", item?.Result, item?.Detail);
        if (text.Contains("失败", StringComparison.OrdinalIgnoreCase)
            || text.Contains("错误", StringComparison.OrdinalIgnoreCase)
            || text.Contains("NotFound", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Failed", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Error", StringComparison.OrdinalIgnoreCase))
        {
            return "错误";
        }

        if (text.Contains("跳过", StringComparison.OrdinalIgnoreCase)
            || text.Contains("警告", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Skipped", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Warning", StringComparison.OrdinalIgnoreCase))
        {
            return "警告";
        }

        return "正常";
    }

    private static bool IsAll(string value)
    {
        return string.Equals(value, "all", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "*", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "全部", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsQueue(string value)
    {
        return string.Equals(value, "queue", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "queued", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "队列", StringComparison.OrdinalIgnoreCase);
    }

    private static GameServerAdminRobotOperationItemResultDto CreateOperationItem(
        string characterName,
        string source,
        string result,
        string detail)
    {
        return new GameServerAdminRobotOperationItemResultDto
        {
            CharacterName = string.IsNullOrWhiteSpace(characterName) ? "-" : characterName.Trim(),
            Source = source ?? string.Empty,
            Result = result ?? string.Empty,
            Detail = detail ?? string.Empty
        };
    }

    private sealed class QueuedRobotControlWorkItem
    {
        public QueuedRobotControlWorkItem(
            string taskId,
            string action,
            string target,
            Func<CancellationToken, object> execute)
        {
            TaskId = taskId ?? string.Empty;
            Action = action ?? string.Empty;
            Target = target ?? string.Empty;
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public string TaskId { get; }

        public string Action { get; }

        public string Target { get; }

        public Func<CancellationToken, object> Execute { get; }
    }

    private sealed class RobotPlayerRuntimeStateOptionsAdapter
    {
        private readonly GameServerAdminRobotStartRequestDto request;

        public RobotPlayerRuntimeStateOptionsAdapter(GameServerAdminRobotStartRequestDto request)
        {
            this.request = request;
        }

        public AutoLoginRobotQueueOptions ToQueueOptions()
        {
            return new AutoLoginRobotQueueOptions
            {
                StartAiThread = request.StartAiThread,
                RequireMapExists = request.RequireMapExists,
                ValidateMapCoordinates = request.ValidateMapCoordinates,
                SkipExistingOnlineCharacters = request.SkipExistingOnlineCharacters,
                MaxQueueAdds = request.Count
            };
        }
    }
}
