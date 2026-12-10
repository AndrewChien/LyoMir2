using System.Text;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminRobotOperationRetryQueueService : IAdminRobotOperationRetryQueueService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private static readonly HashSet<string> SupportedRequestKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        "Start",
        "Kick",
        "ReloadConfig",
        "StateSnapshot",
        "StateRestore"
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminAuditSink auditSink;
    private readonly SemaphoreSlim gate = new(1, 1);

    public AdminRobotOperationRetryQueueService(AdminProjectOptions options, IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminRobotOperationRetryQueueDto> GetQueueAsync(CancellationToken cancellationToken = default)
    {
        var records = await ReadRecordsAsync(cancellationToken).ConfigureAwait(false);
        var control = await GetControlAsync(cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        var latest = records
            .GroupBy(item => item.JobId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .First())
            .OrderByDescending(item => GetStatusWeight(item.Status))
            .ThenByDescending(item => item.DueAtUtc <= now && IsPending(item.Status))
            .ThenByDescending(item => item.Priority)
            .ThenBy(item => item.DueAtUtc)
            .Take(500)
            .ToArray();

        return new AdminRobotOperationRetryQueueDto
        {
            GeneratedAtUtc = now,
            Control = control,
            TotalHistoryCount = records.Count,
            PendingCount = latest.Count(item => IsPending(item.Status)),
            RunningCount = latest.Count(item => string.Equals(item.Status, "执行中", StringComparison.OrdinalIgnoreCase)),
            CompletedCount = latest.Count(item => string.Equals(item.Status, "已完成", StringComparison.OrdinalIgnoreCase)),
            FailedCount = latest.Count(item => string.Equals(item.Status, "重试失败", StringComparison.OrdinalIgnoreCase)),
            CancelledCount = latest.Count(item => string.Equals(item.Status, "已取消", StringComparison.OrdinalIgnoreCase)),
            DueCount = latest.Count(item => IsPending(item.Status) && item.DueAtUtc <= now),
            Items = latest,
            RecentEvents = records
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .Take(100)
                .ToArray()
        };
    }

    public async ValueTask<AdminRobotOperationRetryControlDto> GetControlAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadControlUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> EnqueueAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationRetryEnqueueRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.OriginalAuditId <= 0)
        {
            throw new ArgumentException("原始记录 ID 必须大于 0。", nameof(request));
        }

        var requestKind = NormalizeRequestKind(request.RequestKind);
        ValidateRequestJson(requestKind, request.RequestJson);
        var now = DateTimeOffset.UtcNow;
        var record = new AdminRobotOperationRetryJobDto
        {
            JobId = Guid.NewGuid().ToString("N"),
            Version = 1,
            OriginalAuditId = request.OriginalAuditId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            DueAtUtc = (request.DueAtUtc ?? now).ToUniversalTime(),
            Status = "待执行",
            RequestKind = requestKind,
            RequestJson = NormalizeText(request.RequestJson, 4000, nameof(request.RequestJson)),
            ActionName = NormalizeText(request.ActionName, 80, nameof(request.ActionName)),
            Target = NormalizeText(request.Target, 180, nameof(request.Target)),
            ResultName = NormalizeText(request.ResultName, 20, nameof(request.ResultName)),
            BatchKind = NormalizeText(request.BatchKind, 40, nameof(request.BatchKind)),
            Priority = Math.Max(0, request.Priority),
            TotalItemCount = Math.Max(0, request.TotalItemCount),
            SuccessItemCount = Math.Max(0, request.SuccessItemCount),
            WarningItemCount = Math.Max(0, request.WarningItemCount),
            FailedItemCount = Math.Max(0, request.FailedItemCount),
            AttemptCount = 0,
            MaxAttempts = Math.Clamp(request.MaxAttempts, 1, 5),
            Summary = NormalizeText(request.Summary, 500, nameof(request.Summary)),
            EvidenceSummary = NormalizeText(request.EvidenceSummary, 800, nameof(request.EvidenceSummary)),
            LastActor = NormalizeActor(actor)
        };

        await AppendRecordAsync(record, cancellationToken).ConfigureAwait(false);
        await AppendAuditAsync(actor, clientIp, "EnqueueRobotOperationRetry", record, cancellationToken).ConfigureAwait(false);
        return record;
    }

    public async ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> GetDueJobsAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var queue = await GetQueueAsync(cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        return queue.Items
            .Where(item => IsPending(item.Status) && item.DueAtUtc <= now)
            .OrderByDescending(item => item.Priority)
            .ThenBy(item => item.DueAtUtc)
            .Take(Math.Clamp(take, 1, 20))
            .ToArray();
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> MarkRunningAsync(
        string actor,
        string jobId,
        CancellationToken cancellationToken = default)
    {
        return await UpdateAsync(actor, null, jobId, previous => previous with
        {
            Status = "执行中",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = DateTimeOffset.UtcNow,
            AttemptCount = previous.AttemptCount + 1,
            LastActor = NormalizeActor(actor)
        }, "StartRobotOperationRetry", cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> CompleteAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        CancellationToken cancellationToken = default)
    {
        return await UpdateAsync(actor, null, jobId, previous => previous with
        {
            Status = "已完成",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            LastResultName = NormalizeText(resultName, 20, nameof(resultName)),
            LastMessage = NormalizeText(message, 1000, nameof(message)),
            LastActor = NormalizeActor(actor)
        }, "CompleteRobotOperationRetry", cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> ScheduleRetryAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        DateTimeOffset nextDueAtUtc,
        CancellationToken cancellationToken = default)
    {
        return await UpdateAsync(actor, null, jobId, previous => previous with
        {
            Status = "待执行",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            DueAtUtc = nextDueAtUtc.ToUniversalTime(),
            LastResultName = NormalizeText(resultName, 20, nameof(resultName)),
            LastMessage = NormalizeText(message, 1000, nameof(message)),
            LastActor = NormalizeActor(actor)
        }, "ScheduleRobotOperationRetry", cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> FailAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        CancellationToken cancellationToken = default)
    {
        return await UpdateAsync(actor, null, jobId, previous => previous with
        {
            Status = "重试失败",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            LastResultName = NormalizeText(resultName, 20, nameof(resultName)),
            LastMessage = NormalizeText(message, 1000, nameof(message)),
            LastActor = NormalizeActor(actor)
        }, "FailRobotOperationRetry", cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminRobotOperationRetryJobDto> CancelAsync(
        string actor,
        string? clientIp,
        string jobId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        return await UpdateAsync(actor, clientIp, jobId, previous =>
        {
            if (!string.Equals(previous.Status, "待执行", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("只有待执行的假人自动重试任务可以取消。");
            }

            return previous with
            {
                Status = "已取消",
                UpdatedAtUtc = DateTimeOffset.UtcNow,
                CompletedAtUtc = DateTimeOffset.UtcNow,
                LastResultName = "已取消",
                LastMessage = NormalizeText(reason, 1000, nameof(reason)),
                LastActor = NormalizeActor(actor)
            };
        }, "CancelRobotOperationRetry", cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> RecoverRunningJobsAsync(
        string actor,
        DateTimeOffset nextDueAtUtc,
        CancellationToken cancellationToken = default)
    {
        var queue = await GetQueueAsync(cancellationToken).ConfigureAwait(false);
        var running = queue.Items
            .Where(item => string.Equals(item.Status, "执行中", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var recovered = new List<AdminRobotOperationRetryJobDto>();
        foreach (var item in running)
        {
            var record = await UpdateAsync(actor, null, item.JobId, previous =>
            {
                if (!string.Equals(previous.Status, "执行中", StringComparison.OrdinalIgnoreCase))
                {
                    return previous;
                }

                return previous with
                {
                    Status = "待执行",
                    UpdatedAtUtc = DateTimeOffset.UtcNow,
                    DueAtUtc = nextDueAtUtc.ToUniversalTime(),
                    StartedAtUtc = null,
                    LastResultName = "恢复",
                    LastMessage = "AdminWeb 启动时发现上次未完成的执行中任务，已重新放回待执行队列。",
                    LastActor = NormalizeActor(actor)
                };
            }, "RecoverRobotOperationRetry", cancellationToken).ConfigureAwait(false);
            recovered.Add(record);
        }

        return recovered;
    }

    public async ValueTask<AdminRobotOperationRetryControlDto> SetControlAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationRetryControlRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var now = DateTimeOffset.UtcNow;
        var record = new AdminRobotOperationRetryControlDto
        {
            GeneratedAtUtc = now,
            IsPaused = request.IsPaused,
            UpdatedAtUtc = now,
            UpdatedBy = NormalizeActor(actor),
            Reason = NormalizeText(request.Reason, 1000, nameof(request.Reason))
        };

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(options.AuditLogRoot);
            var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(ControlPath, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = now,
            Actor = NormalizeActor(actor),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "UpdateRobotOperationRetryControl",
            Target = "RobotOperationRetry:Control",
            Result = request.IsPaused ? "Paused" : "Resumed",
            Detail = JsonSerializer.Serialize(record, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return record;
    }

    private string LedgerPath => Path.Combine(options.AuditLogRoot, "robot-operation-retry-jobs.jsonl");

    private string ControlPath => Path.Combine(options.AuditLogRoot, "robot-operation-retry-control.jsonl");

    private async ValueTask<AdminRobotOperationRetryJobDto> UpdateAsync(
        string actor,
        string? clientIp,
        string jobId,
        Func<AdminRobotOperationRetryJobDto, AdminRobotOperationRetryJobDto> update,
        string auditAction,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        AdminRobotOperationRetryJobDto next;
        try
        {
            var records = await ReadRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var previous = records
                .Where(item => string.Equals(item.JobId, jobId, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("未找到假人重试任务: " + jobId);
            next = update(previous) with
            {
                Version = previous.Version + 1,
                CreatedAtUtc = previous.CreatedAtUtc,
                JobId = previous.JobId
            };

            await AppendRecordUnlockedAsync(next, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }

        await AppendAuditAsync(actor, clientIp, auditAction, next, cancellationToken).ConfigureAwait(false);
        return next;
    }

    private async ValueTask AppendRecordAsync(AdminRobotOperationRetryJobDto record, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await AppendRecordUnlockedAsync(record, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask AppendRecordUnlockedAsync(AdminRobotOperationRetryJobDto record, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(options.AuditLogRoot);
        var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;
        await File.AppendAllTextAsync(LedgerPath, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> ReadRecordsAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> ReadRecordsUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(LedgerPath))
        {
            return Array.Empty<AdminRobotOperationRetryJobDto>();
        }

        var result = new List<AdminRobotOperationRetryJobDto>();
        var lines = await File.ReadAllLinesAsync(LedgerPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotOperationRetryJobDto>(line, JsonOptions);
                if (record is not null && !string.IsNullOrWhiteSpace(record.JobId))
                {
                    result.Add(record);
                }
            }
            catch (JsonException)
            {
            }
        }

        return result;
    }

    private async ValueTask<AdminRobotOperationRetryControlDto> ReadControlUnlockedAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        if (!File.Exists(ControlPath))
        {
            return new AdminRobotOperationRetryControlDto
            {
                GeneratedAtUtc = now,
                UpdatedAtUtc = now,
                UpdatedBy = "system",
                Reason = "自动重试队列正常运行。"
            };
        }

        AdminRobotOperationRetryControlDto? latest = null;
        var lines = await File.ReadAllLinesAsync(ControlPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotOperationRetryControlDto>(line, JsonOptions);
                if (record is not null)
                {
                    latest = record;
                }
            }
            catch (JsonException)
            {
            }
        }

        return latest is null
            ? new AdminRobotOperationRetryControlDto
            {
                GeneratedAtUtc = now,
                UpdatedAtUtc = now,
                UpdatedBy = "system",
                Reason = "自动重试队列正常运行。"
            }
            : latest with { GeneratedAtUtc = now };
    }

    private async ValueTask AppendAuditAsync(
        string actor,
        string? clientIp,
        string action,
        AdminRobotOperationRetryJobDto record,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = NormalizeActor(actor),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = action,
            Target = "RobotOperationRetry:" + record.JobId,
            Result = record.Status,
            Detail = JsonSerializer.Serialize(record, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeRequestKind(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized) || !SupportedRequestKinds.Contains(normalized))
        {
            throw new ArgumentException("假人重试请求类型不受支持: " + normalized);
        }

        return normalized;
    }

    private static void ValidateRequestJson(string requestKind, string requestJson)
    {
        if (string.IsNullOrWhiteSpace(requestJson))
        {
            throw new ArgumentException("假人重试请求内容不能为空。", nameof(requestJson));
        }

        try
        {
            using var document = JsonDocument.Parse(requestJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("假人重试请求内容必须是 JSON 对象。", nameof(requestJson));
            }
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("假人重试请求 JSON 无法解析: " + ex.Message, nameof(requestJson), ex);
        }
    }

    private static bool IsPending(string status)
    {
        return string.Equals(status, "待执行", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetStatusWeight(string status)
    {
        return status switch
        {
            "执行中" => 60,
            "待执行" => 50,
            "重试失败" => 40,
            "已完成" => 10,
            "已取消" => 5,
            _ => 20
        };
    }

    private static string NormalizeText(string value, int maxLength, string parameterName)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        if (normalized.Length > maxLength)
        {
            normalized = normalized[..maxLength];
        }

        return normalized;
    }

    private static string NormalizeActor(string actor)
    {
        return string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim();
    }
}
