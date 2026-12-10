using System.Text.Json;
using AdminContracts;
using AdminCore;

namespace AdminWeb;

public sealed class RobotOperationRetryHostedService : BackgroundService
{
    private const string WorkerActor = "AdminWebRetryWorker";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly IAdminRobotOperationRetryQueueService retryQueueService;
    private readonly IAdminRobotModuleService robotModuleService;
    private readonly GameServerRuntimeProxyService runtimeProxyService;
    private readonly ILogger<RobotOperationRetryHostedService> logger;

    public RobotOperationRetryHostedService(
        IAdminRobotOperationRetryQueueService retryQueueService,
        IAdminRobotModuleService robotModuleService,
        GameServerRuntimeProxyService runtimeProxyService,
        ILogger<RobotOperationRetryHostedService> logger)
    {
        this.retryQueueService = retryQueueService ?? throw new ArgumentNullException(nameof(retryQueueService));
        this.robotModuleService = robotModuleService ?? throw new ArgumentNullException(nameof(robotModuleService));
        this.runtimeProxyService = runtimeProxyService ?? throw new ArgumentNullException(nameof(runtimeProxyService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RecoverRunningJobsOnStartupAsync(stoppingToken).ConfigureAwait(false);
        await DelaySafelyAsync(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var control = await retryQueueService.GetControlAsync(stoppingToken).ConfigureAwait(false);
                if (control.IsPaused)
                {
                    await DelaySafelyAsync(TimeSpan.FromSeconds(10), stoppingToken).ConfigureAwait(false);
                    continue;
                }

                var dueJobs = await retryQueueService.GetDueJobsAsync(3, stoppingToken).ConfigureAwait(false);
                foreach (var job in dueJobs)
                {
                    if (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    await ProcessJobAsync(job, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "假人自动重试队列轮询失败。");
            }

            await DelaySafelyAsync(TimeSpan.FromSeconds(10), stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task RecoverRunningJobsOnStartupAsync(CancellationToken stoppingToken)
    {
        try
        {
            var recovered = await retryQueueService
                .RecoverRunningJobsAsync(WorkerActor, DateTimeOffset.UtcNow.AddSeconds(10), stoppingToken)
                .ConfigureAwait(false);
            if (recovered.Count > 0)
            {
                logger.LogInformation("已恢复 {Count} 个假人自动重试执行中任务。", recovered.Count);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "假人自动重试执行中任务恢复失败。");
        }
    }

    private async Task ProcessJobAsync(AdminRobotOperationRetryJobDto job, CancellationToken cancellationToken)
    {
        var running = await retryQueueService.MarkRunningAsync(WorkerActor, job.JobId, cancellationToken).ConfigureAwait(false);
        await UpdateBatchStatusAsync(running, "核对中", "自动重试任务开始执行，任务 ID：" + running.JobId, null, cancellationToken).ConfigureAwait(false);

        try
        {
            var result = await ExecuteRobotOperationAsync(running, cancellationToken).ConfigureAwait(false);
            var resultName = ResolveResultName(result);
            var message = BuildResultMessage(result);
            if (resultName == "成功")
            {
                await retryQueueService.CompleteAsync(WorkerActor, running.JobId, resultName, message, cancellationToken).ConfigureAwait(false);
                await UpdateBatchStatusAsync(running, "已核对", "自动重试已完成，结果：" + resultName + "；" + message, null, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (running.AttemptCount < running.MaxAttempts)
            {
                var nextDueAtUtc = DateTimeOffset.UtcNow.Add(BuildRetryDelay(running.AttemptCount));
                await retryQueueService.ScheduleRetryAsync(WorkerActor, running.JobId, resultName, message, nextDueAtUtc, cancellationToken).ConfigureAwait(false);
                await UpdateBatchStatusAsync(running, "待重试", "自动重试暂未成功，结果：" + resultName + "；下次执行：" + nextDueAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") + "；" + message, nextDueAtUtc, cancellationToken).ConfigureAwait(false);
                return;
            }

            await retryQueueService.FailAsync(WorkerActor, running.JobId, resultName, message, cancellationToken).ConfigureAwait(false);
            await UpdateBatchStatusAsync(running, "待重试", "自动重试已达到最大次数，结果：" + resultName + "；" + message, DateTimeOffset.UtcNow.AddHours(1), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (running.AttemptCount < running.MaxAttempts)
            {
                var nextDueAtUtc = DateTimeOffset.UtcNow.Add(BuildRetryDelay(running.AttemptCount));
                await retryQueueService.ScheduleRetryAsync(WorkerActor, running.JobId, "失败", ex.Message, nextDueAtUtc, cancellationToken).ConfigureAwait(false);
                await UpdateBatchStatusAsync(running, "待重试", "自动重试执行异常，已排入下一次执行；下次执行：" + nextDueAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") + "；异常：" + ex.Message, nextDueAtUtc, cancellationToken).ConfigureAwait(false);
                return;
            }

            await retryQueueService.FailAsync(WorkerActor, running.JobId, "失败", ex.Message, cancellationToken).ConfigureAwait(false);
            await UpdateBatchStatusAsync(running, "待重试", "自动重试执行异常且已达到最大次数；异常：" + ex.Message, DateTimeOffset.UtcNow.AddHours(1), cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<object> ExecuteRobotOperationAsync(AdminRobotOperationRetryJobDto job, CancellationToken cancellationToken)
    {
        return job.RequestKind switch
        {
            "Start" => await runtimeProxyService.StartRobotsAsync(
                WorkerActor,
                null,
                ReadPayload<GameServerAdminRobotStartRequestDto>(job),
                cancellationToken).ConfigureAwait(false),
            "Kick" => await runtimeProxyService.KickRobotsAsync(
                WorkerActor,
                null,
                ReadPayload<GameServerAdminRobotKickRequestDto>(job),
                cancellationToken).ConfigureAwait(false),
            "ReloadConfig" => await runtimeProxyService.ReloadRobotConfigsAsync(
                WorkerActor,
                null,
                ReadPayload<GameServerAdminRobotConfigReloadRequestDto>(job),
                cancellationToken).ConfigureAwait(false),
            "StateSnapshot" => await runtimeProxyService.SaveRobotStateSnapshotAsync(
                WorkerActor,
                null,
                cancellationToken).ConfigureAwait(false),
            "StateRestore" => await runtimeProxyService.RestoreRobotStateSnapshotAsync(
                WorkerActor,
                null,
                ReadPayload<GameServerAdminRobotStateRestoreRequestDto>(job),
                cancellationToken).ConfigureAwait(false),
            _ => throw new InvalidOperationException("假人重试请求类型不受支持: " + job.RequestKind)
        };
    }

    private async Task UpdateBatchStatusAsync(
        AdminRobotOperationRetryJobDto job,
        string status,
        string note,
        DateTimeOffset? followUpAtUtc,
        CancellationToken cancellationToken)
    {
        if (job.OriginalAuditId <= 0)
        {
            return;
        }

        await robotModuleService.UpsertOperationBatchAsync(
            WorkerActor,
            null,
            new AdminRobotOperationBatchUpdateRequestDto
            {
                AuditId = job.OriginalAuditId,
                OccurredAtUtc = job.CreatedAtUtc,
                ActionName = job.ActionName,
                Target = job.Target,
                ResultName = string.IsNullOrWhiteSpace(job.ResultName) ? job.LastResultName : job.ResultName,
                BatchKind = job.BatchKind,
                Status = status,
                Priority = job.Priority,
                TotalItemCount = job.TotalItemCount,
                SuccessItemCount = job.SuccessItemCount,
                WarningItemCount = job.WarningItemCount,
                FailedItemCount = job.FailedItemCount,
                Summary = job.Summary,
                Note = note,
                EvidenceSummary = job.EvidenceSummary,
                FollowUpAtUtc = followUpAtUtc
            },
            cancellationToken).ConfigureAwait(false);
    }

    private static T ReadPayload<T>(AdminRobotOperationRetryJobDto job)
    {
        return JsonSerializer.Deserialize<T>(job.RequestJson, JsonOptions)
            ?? throw new InvalidOperationException("假人重试请求内容无法解析: " + job.JobId);
    }

    private static string ResolveResultName(object result)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(result, JsonOptions));
        var root = document.RootElement;
        if (TryGetJsonBoolean(root, "Success") == false
            || HasNonEmptyJsonArray(root, "Errors")
            || HasPositiveJsonNumber(root, "Failed", "FailedCount", "ErrorCount")
            || HasOperationItemStatus(root, "失败"))
        {
            return "失败";
        }

        if (HasNonEmptyJsonArray(root, "Warnings")
            || HasPositiveJsonNumber(
                root,
                "SkippedCount",
                "SkippedGhost",
                "DuplicateCount",
                "ExistingOnlineCount",
                "MapInvalidCount",
                "LimitSkippedCount",
                "KeptPrevious")
            || HasOperationItemStatus(root, "警告"))
        {
            return "警告";
        }

        return "成功";
    }

    private static string BuildResultMessage(object result)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(result, JsonOptions));
        var root = document.RootElement;
        if (TryGetJsonString(root, "Summary", out var summary))
        {
            return summary;
        }

        if (TryGetJsonString(root, "Message", out var message))
        {
            return message;
        }

        return "GameSvr 已返回假人控制结果。";
    }

    private static TimeSpan BuildRetryDelay(int attemptCount)
    {
        var minutes = Math.Clamp(Math.Pow(2, Math.Max(0, attemptCount - 1)), 1, 30);
        return TimeSpan.FromMinutes(minutes);
    }

    private static bool? TryGetJsonBoolean(JsonElement root, string propertyName)
    {
        if (TryGetJsonProperty(root, propertyName, out var value)
            && value.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return value.GetBoolean();
        }

        return null;
    }

    private static bool TryGetJsonString(JsonElement root, string propertyName, out string value)
    {
        if (TryGetJsonProperty(root, propertyName, out var element)
            && element.ValueKind == JsonValueKind.String)
        {
            value = element.GetString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }

        value = string.Empty;
        return false;
    }

    private static bool HasPositiveJsonNumber(JsonElement root, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (TryGetJsonProperty(root, propertyName, out var value)
                && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out var result)
                && result > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNonEmptyJsonArray(JsonElement root, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (TryGetJsonProperty(root, propertyName, out var value)
                && value.ValueKind == JsonValueKind.Array
                && value.GetArrayLength() > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOperationItemStatus(JsonElement root, string status)
    {
        if (!TryGetJsonProperty(root, "Items", out var itemsElement)
            || itemsElement.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var item in itemsElement.EnumerateArray())
        {
            var result = TryGetJsonString(item, "Result", out var text) ? text : string.Empty;
            if (GetOperationItemStatus(result) == status)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetJsonProperty(JsonElement root, string propertyName, out JsonElement value)
    {
        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in root.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static string GetOperationItemStatus(string result)
    {
        if (result.Contains("Failed", StringComparison.OrdinalIgnoreCase)
            || result.Contains("NotFound", StringComparison.OrdinalIgnoreCase)
            || result.Contains("Error", StringComparison.OrdinalIgnoreCase)
            || result.Contains("失败", StringComparison.OrdinalIgnoreCase)
            || result.Contains("错误", StringComparison.OrdinalIgnoreCase))
        {
            return "失败";
        }

        if (result.Contains("Skipped", StringComparison.OrdinalIgnoreCase)
            || result.Contains("Ghost", StringComparison.OrdinalIgnoreCase)
            || result.Contains("Warning", StringComparison.OrdinalIgnoreCase)
            || result.Contains("Kept", StringComparison.OrdinalIgnoreCase)
            || result.Contains("跳过", StringComparison.OrdinalIgnoreCase)
            || result.Contains("警告", StringComparison.OrdinalIgnoreCase))
        {
            return "警告";
        }

        return "成功";
    }

    private static async Task DelaySafelyAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
