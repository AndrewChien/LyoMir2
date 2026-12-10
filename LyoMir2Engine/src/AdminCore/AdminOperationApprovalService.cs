using System.Text;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminOperationApprovalService : IAdminOperationApprovalService
{
    private const string GmSourceName = "GM 工具";
    private const string RuntimeSourceName = "运行态写入";
    private const string RobotSourceName = "假人控制";
    private const string ServiceSourceName = "服务控制";
    private const string EnvirSourceName = "Envir 配置";
    private const string BackupRestoreSourceName = "备份恢复";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private static readonly string[] ApprovalStatuses =
    [
        "待核对",
        "核对中",
        "待重试",
        "已核对",
        "已关闭"
    ];

    private static readonly OperationDefinition[] SupportedOperations =
    [
        new("SendGameServerAnnouncement", GmSourceName, "公告发送"),
        new("SendGameServerMailCompensation", GmSourceName, "邮件补偿"),
        new("KickGameServerPlayer", GmSourceName, "玩家踢下线"),
        new("ChangeGameServerModeration", GmSourceName, "禁言封禁处置"),
        new("ReloadGameServerScripts", GmSourceName, "脚本热更"),
        new("ExecuteGameServerCommand", GmSourceName, "命令执行"),
        new("UpdateGameServerGlobalDynamicVar", RuntimeSourceName, "全局变量保存"),
        new("DeleteGameServerGlobalDynamicVar", RuntimeSourceName, "全局变量删除"),
        new("UpdateGameServerMapDynamicVar", RuntimeSourceName, "地图变量保存"),
        new("DeleteGameServerMapDynamicVar", RuntimeSourceName, "地图变量删除"),
        new("UpdateGameServerPlayerDynamicVar", RuntimeSourceName, "玩家变量保存"),
        new("DeleteGameServerPlayerDynamicVar", RuntimeSourceName, "玩家变量删除"),
        new("UpdateGameServerGlobalValue", RuntimeSourceName, "全局值保存"),
        new("ControlGameServerRobotsKick", RobotSourceName, "停止假人/队列"),
        new("ControlGameServerRobotsStart", RobotSourceName, "补足上线"),
        new("ControlGameServerRobotsReloadConfig", RobotSourceName, "重载假人配置"),
        new("ControlGameServerRobotsSaveStateSnapshot", RobotSourceName, "保存运行态"),
        new("ControlGameServerRobotsRestoreStateSnapshot", RobotSourceName, "恢复最近运行态"),
        new("CancelGameServerRobotTask", RobotSourceName, "取消运行中任务"),
        new("StartService", ServiceSourceName, "启动服务"),
        new("StopService", ServiceSourceName, "停止服务"),
        new("DeleteEnvirResource", EnvirSourceName, "删除 Envir 资源"),
        new("ImportEnvirResources", EnvirSourceName, "导入 Envir 资源"),
        new("RestoreConfigurationFileFromBackup", BackupRestoreSourceName, "恢复配置文件"),
        new("RestoreConfigurationBatchFromBackup", BackupRestoreSourceName, "批量恢复配置"),
        new("RestoreBusinessDatabaseFromBackup", BackupRestoreSourceName, "恢复业务数据库")
    ];

    private static readonly IReadOnlyDictionary<string, OperationDefinition> SupportedOperationLookup =
        SupportedOperations.ToDictionary(static item => item.ActionName, StringComparer.OrdinalIgnoreCase);

    private readonly IAdminAuditLogReader auditLogReader;
    private readonly IAdminAuditSink auditSink;
    private readonly AdminProjectOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);

    public AdminOperationApprovalService(
        IAdminAuditLogReader auditLogReader,
        IAdminAuditSink auditSink,
        AdminProjectOptions options)
    {
        this.auditLogReader = auditLogReader ?? throw new ArgumentNullException(nameof(auditLogReader));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask<AdminOperationApprovalLedgerDto> GetLedgerAsync(AdminOperationApprovalQueryDto query, CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeQuery(query);
        var auditQuery = new AdminAuditLogQueryDto
        {
            Take = normalizedQuery.Take,
            FromUtc = normalizedQuery.FromUtc?.ToUniversalTime(),
            ToUtc = normalizedQuery.ToUtc?.ToUniversalTime(),
            ActionPrefixes = SupportedOperations.Select(static item => item.ActionName).ToArray()
        };

        var auditPage = await auditLogReader.SearchAsync(auditQuery, cancellationToken).ConfigureAwait(false);
        var historyRecords = await ReadApprovalRecordsAsync(cancellationToken).ConfigureAwait(false);
        var latestApprovalRecords = historyRecords
            .GroupBy(static item => item.AuditId)
            .Select(static group => group
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .First())
            .ToDictionary(static item => item.AuditId);
        var legacyRobotRecords = await ReadLegacyRobotRecordLookupAsync(cancellationToken).ConfigureAwait(false);
        var items = new List<AdminOperationApprovalItemDto>(auditPage.Items.Count);

        foreach (var entry in auditPage.Items)
        {
            if (!SupportedOperationLookup.TryGetValue(entry.Action, out var definition))
            {
                continue;
            }

            latestApprovalRecords.TryGetValue(entry.Id, out var approvalRecord);
            legacyRobotRecords.TryGetValue(entry.Id, out var legacyRobotRecord);
            var item = BuildItem(entry, definition, approvalRecord, approvalRecord is null ? legacyRobotRecord : null);
            if (MatchesQuery(item, normalizedQuery))
            {
                items.Add(item);
            }
        }

        var now = DateTimeOffset.UtcNow;
        var orderedItems = items
            .OrderByDescending(static item => GetStatusWeight(item.Status))
            .ThenByDescending(item => item.FollowUpAtUtc.HasValue
                && item.FollowUpAtUtc.Value < now
                && !IsClosedStatus(item.Status))
            .ThenByDescending(static item => item.Priority)
            .ThenByDescending(static item => item.UpdatedAtUtc)
            .ThenByDescending(static item => item.OccurredAtUtc)
            .ToArray();

        return new AdminOperationApprovalLedgerDto
        {
            GeneratedAtUtc = now,
            LoadedAuditCount = auditPage.Items.Count,
            FilteredCount = orderedItems.Length,
            ActiveCount = orderedItems.Count(item => !IsClosedStatus(item.Status)),
            ReviewCount = orderedItems.Count(item => string.Equals(item.Status, "待核对", StringComparison.OrdinalIgnoreCase)),
            InProgressCount = orderedItems.Count(item => string.Equals(item.Status, "核对中", StringComparison.OrdinalIgnoreCase)),
            RetryCount = orderedItems.Count(item => string.Equals(item.Status, "待重试", StringComparison.OrdinalIgnoreCase)),
            ClosedCount = orderedItems.Count(item => IsClosedStatus(item.Status)),
            OverdueCount = orderedItems.Count(item => item.FollowUpAtUtc.HasValue
                && item.FollowUpAtUtc.Value < now
                && !IsClosedStatus(item.Status)),
            TicketLinkedCount = orderedItems.Count(item => !string.IsNullOrWhiteSpace(item.TicketId)),
            GmCount = orderedItems.Count(item => string.Equals(item.SourceName, GmSourceName, StringComparison.OrdinalIgnoreCase)),
            RuntimeCount = orderedItems.Count(item => string.Equals(item.SourceName, RuntimeSourceName, StringComparison.OrdinalIgnoreCase)),
            RobotCount = orderedItems.Count(item => string.Equals(item.SourceName, RobotSourceName, StringComparison.OrdinalIgnoreCase)),
            ServiceCount = orderedItems.Count(item => string.Equals(item.SourceName, ServiceSourceName, StringComparison.OrdinalIgnoreCase)),
            EnvirCount = orderedItems.Count(item => string.Equals(item.SourceName, EnvirSourceName, StringComparison.OrdinalIgnoreCase)),
            BackupRestoreCount = orderedItems.Count(item => string.Equals(item.SourceName, BackupRestoreSourceName, StringComparison.OrdinalIgnoreCase)),
            Items = orderedItems,
            RecentEvents = historyRecords
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .Take(100)
                .ToArray()
        };
    }

    public async ValueTask<AdminOperationApprovalRecordDto> UpsertAsync(
        string actor,
        string? clientIp,
        AdminOperationApprovalUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.AuditId <= 0)
        {
            throw new ArgumentException("旧流程记录 ID 必须大于 0。", nameof(request));
        }

        if (!SupportedOperationLookup.TryGetValue((request.ActionName ?? string.Empty).Trim(), out var definition))
        {
            throw new ArgumentException("当前动作暂不支持进入统一旧流程列表。", nameof(request));
        }

        var now = DateTimeOffset.UtcNow;
        var occurredAtUtc = request.OccurredAtUtc == default
            ? now
            : request.OccurredAtUtc.ToUniversalTime();
        var resultName = NormalizeResultName(request.ResultName);
        var status = NormalizeStatus(request.Status, resultName);

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        AdminOperationApprovalRecordDto record;
        try
        {
            var records = await ReadApprovalRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var previous = records
                .Where(item => item.AuditId == request.AuditId)
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .FirstOrDefault();

            AdminRobotOperationBatchRecordDto? legacyRobotRecord = null;
            if (previous is null && string.Equals(definition.SourceName, RobotSourceName, StringComparison.OrdinalIgnoreCase))
            {
                var legacyRecords = await ReadLegacyRobotRecordLookupAsync(cancellationToken).ConfigureAwait(false);
                legacyRecords.TryGetValue(request.AuditId, out legacyRobotRecord);
            }

            var createdAtUtc = previous?.CreatedAtUtc ?? legacyRobotRecord?.CreatedAtUtc ?? now;
            var version = previous is not null
                ? previous.Version + 1
                : legacyRobotRecord is not null
                    ? legacyRobotRecord.Version + 1
                    : 1;
            var approvalId = string.IsNullOrWhiteSpace(previous?.ApprovalId)
                ? "audit-" + request.AuditId
                : previous.ApprovalId;

            record = new AdminOperationApprovalRecordDto
            {
                ApprovalId = approvalId,
                Version = version,
                CreatedAtUtc = createdAtUtc,
                UpdatedAtUtc = now,
                AuditId = request.AuditId,
                OccurredAtUtc = occurredAtUtc,
                SourceName = definition.SourceName,
                OperationName = definition.OperationName,
                ActionName = definition.ActionName,
                Target = NormalizeText(request.Target, 180, nameof(request.Target)),
                ResultName = resultName,
                Status = status,
                Priority = Math.Clamp(request.Priority, 0, 100),
                Summary = NormalizeText(request.Summary, 500, nameof(request.Summary)),
                TicketId = NormalizeOptionalText(request.TicketId, 80, nameof(request.TicketId)),
                TicketSummary = NormalizeOptionalText(request.TicketSummary, 300, nameof(request.TicketSummary)),
                ReviewNote = NormalizeOptionalText(request.ReviewNote, 1200, nameof(request.ReviewNote)),
                EvidenceSummary = NormalizeOptionalText(request.EvidenceSummary, 800, nameof(request.EvidenceSummary)),
                FollowUpAtUtc = request.FollowUpAtUtc?.ToUniversalTime(),
                LastActor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim()
            };

            Directory.CreateDirectory(options.AuditLogRoot);
            var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(OperationApprovalLedgerPath, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = now,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim(),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "UpdateOperationApprovalStatus",
            Target = "OperationApproval:" + request.AuditId,
            Result = IsClosedStatus(status) ? "Closed" : "Open",
            Detail = JsonSerializer.Serialize(new
            {
                Request = request,
                Record = record
            }, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return record;
    }

    private string OperationApprovalLedgerPath => Path.Combine(options.AuditLogRoot, "operation-approval-ledger.jsonl");

    private string LegacyRobotLedgerPath => Path.Combine(options.AuditLogRoot, "robot-operation-batch-status.jsonl");

    private async ValueTask<IReadOnlyList<AdminOperationApprovalRecordDto>> ReadApprovalRecordsAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadApprovalRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<IReadOnlyList<AdminOperationApprovalRecordDto>> ReadApprovalRecordsUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(OperationApprovalLedgerPath))
        {
            return Array.Empty<AdminOperationApprovalRecordDto>();
        }

        var result = new List<AdminOperationApprovalRecordDto>();
        var lines = await File.ReadAllLinesAsync(OperationApprovalLedgerPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminOperationApprovalRecordDto>(line, JsonOptions);
                if (record is not null && record.AuditId > 0)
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

    private async ValueTask<IReadOnlyDictionary<long, AdminRobotOperationBatchRecordDto>> ReadLegacyRobotRecordLookupAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(LegacyRobotLedgerPath))
        {
            return new Dictionary<long, AdminRobotOperationBatchRecordDto>();
        }

        var result = new Dictionary<long, AdminRobotOperationBatchRecordDto>();
        var lines = await File.ReadAllLinesAsync(LegacyRobotLedgerPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotOperationBatchRecordDto>(line, JsonOptions);
                if (record is null || record.AuditId <= 0)
                {
                    continue;
                }

                if (!result.TryGetValue(record.AuditId, out var previous)
                    || previous.UpdatedAtUtc < record.UpdatedAtUtc
                    || (previous.UpdatedAtUtc == record.UpdatedAtUtc && previous.Version < record.Version))
                {
                    result[record.AuditId] = record;
                }
            }
            catch (JsonException)
            {
            }
        }

        return result;
    }

    private static AdminOperationApprovalItemDto BuildItem(
        AdminAuditLogEntryDto entry,
        OperationDefinition definition,
        AdminOperationApprovalRecordDto? approvalRecord,
        AdminRobotOperationBatchRecordDto? legacyRobotRecord)
    {
        var resultName = approvalRecord is not null
            ? NormalizeResultName(approvalRecord.ResultName)
            : legacyRobotRecord is not null
                ? NormalizeResultName(legacyRobotRecord.ResultName)
                : TranslateAuditResult(entry.Result);
        var status = approvalRecord is not null
            ? NormalizeStatus(approvalRecord.Status, resultName)
            : legacyRobotRecord is not null
                ? NormalizeStatus(legacyRobotRecord.Status, resultName)
                : BuildDefaultStatus(resultName);
        var summary = FirstNonEmpty(
            approvalRecord?.Summary,
            legacyRobotRecord?.Summary,
            BuildAuditSummary(entry, definition));
        var evidenceSummary = FirstNonEmpty(
            approvalRecord?.EvidenceSummary,
            legacyRobotRecord?.EvidenceSummary,
            BuildAuditEvidenceSummary(entry));
        var priority = approvalRecord?.Priority
            ?? legacyRobotRecord?.Priority
            ?? BuildDefaultPriority(definition, resultName, entry.Target);

        return new AdminOperationApprovalItemDto
        {
            ApprovalId = string.IsNullOrWhiteSpace(approvalRecord?.ApprovalId) ? "audit-" + entry.Id : approvalRecord.ApprovalId,
            Version = approvalRecord?.Version ?? legacyRobotRecord?.Version ?? 0,
            CreatedAtUtc = approvalRecord?.CreatedAtUtc ?? legacyRobotRecord?.CreatedAtUtc ?? entry.OccurredAtUtc,
            UpdatedAtUtc = approvalRecord?.UpdatedAtUtc ?? legacyRobotRecord?.UpdatedAtUtc ?? entry.OccurredAtUtc,
            AuditId = entry.Id,
            OccurredAtUtc = entry.OccurredAtUtc,
            SourceName = definition.SourceName,
            OperationName = definition.OperationName,
            ActionName = definition.ActionName,
            Target = NormalizeDisplayText(entry.Target),
            ResultName = resultName,
            Status = status,
            Priority = Math.Clamp(priority, 0, 100),
            Summary = summary,
            TicketId = approvalRecord?.TicketId ?? string.Empty,
            TicketSummary = approvalRecord?.TicketSummary ?? string.Empty,
            ReviewNote = approvalRecord?.ReviewNote ?? legacyRobotRecord?.Note ?? string.Empty,
            EvidenceSummary = evidenceSummary,
            FollowUpAtUtc = approvalRecord?.FollowUpAtUtc ?? legacyRobotRecord?.FollowUpAtUtc,
            Actor = NormalizeDisplayText(entry.Actor),
            ClientIp = NormalizeDisplayText(entry.ClientIp),
            LastActor = FirstNonEmpty(approvalRecord?.LastActor, legacyRobotRecord?.LastActor, entry.Actor),
            Detail = entry.Detail ?? string.Empty,
            Diff = entry.Diff ?? string.Empty,
            BeforeSnapshot = entry.BeforeSnapshot ?? string.Empty,
            AfterSnapshot = entry.AfterSnapshot ?? string.Empty,
            Exception = entry.Exception ?? string.Empty
        };
    }

    private static AdminOperationApprovalQueryDto NormalizeQuery(AdminOperationApprovalQueryDto? query)
    {
        query ??= new AdminOperationApprovalQueryDto();
        return new AdminOperationApprovalQueryDto
        {
            Take = Math.Clamp(query.Take, 1, 5000),
            FromUtc = query.FromUtc?.ToUniversalTime(),
            ToUtc = query.ToUtc?.ToUniversalTime(),
            Source = (query.Source ?? string.Empty).Trim(),
            Status = (query.Status ?? string.Empty).Trim(),
            Result = NormalizeQueryResult(query.Result),
            Keyword = (query.Keyword ?? string.Empty).Trim()
        };
    }

    private static bool MatchesQuery(AdminOperationApprovalItemDto item, AdminOperationApprovalQueryDto query)
    {
        if (!string.IsNullOrWhiteSpace(query.Source)
            && !string.Equals(item.SourceName, query.Source, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(query.Status)
            && !string.Equals(item.Status, query.Status, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(query.Result)
            && !string.Equals(item.ResultName, query.Result, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(query.Keyword))
        {
            return true;
        }

        var keyword = query.Keyword;
        return Contains(item.SourceName, keyword)
            || Contains(item.OperationName, keyword)
            || Contains(item.ActionName, keyword)
            || Contains(item.Target, keyword)
            || Contains(item.ResultName, keyword)
            || Contains(item.Status, keyword)
            || Contains(item.Summary, keyword)
            || Contains(item.TicketId, keyword)
            || Contains(item.TicketSummary, keyword)
            || Contains(item.ReviewNote, keyword)
            || Contains(item.EvidenceSummary, keyword)
            || Contains(item.Actor, keyword)
            || Contains(item.LastActor, keyword)
            || Contains(item.ClientIp, keyword)
            || Contains(item.Detail, keyword)
            || Contains(item.Diff, keyword)
            || Contains(item.Exception, keyword);
    }

    private static string BuildAuditSummary(AdminAuditLogEntryDto entry, OperationDefinition definition)
    {
        using var detailDocument = TryParseJson(entry.Detail);
        if (detailDocument is not null)
        {
            var root = detailDocument.RootElement;
            if (TryGetProperty(root, "result", out var resultElement))
            {
                var resultSummary = FirstNonEmpty(
                    GetString(resultElement, "summary"),
                    GetString(resultElement, "message"),
                    GetString(resultElement, "output"),
                    GetString(resultElement, "reason"),
                    GetString(resultElement, "detail"));
                if (!string.IsNullOrWhiteSpace(resultSummary))
                {
                    return resultSummary;
                }
            }

            var topLevelSummary = FirstNonEmpty(
                GetString(root, "summary"),
                GetString(root, "message"),
                GetString(root, "error"));
            if (!string.IsNullOrWhiteSpace(topLevelSummary))
            {
                return topLevelSummary;
            }

            if (TryGetProperty(root, "request", out var requestElement))
            {
                var requestSummary = BuildRequestSummary(definition, requestElement, entry.Target);
                if (!string.IsNullOrWhiteSpace(requestSummary))
                {
                    return requestSummary;
                }
            }
        }

        var exceptionSummary = NormalizeDisplayText(entry.Exception);
        if (!string.IsNullOrWhiteSpace(exceptionSummary))
        {
            return exceptionSummary;
        }

        return definition.OperationName + "：" + NormalizeDisplayText(entry.Target);
    }

    private static string BuildAuditEvidenceSummary(AdminAuditLogEntryDto entry)
    {
        var segments = new List<string>();
        using var detailDocument = TryParseJson(entry.Detail);
        if (detailDocument is not null)
        {
            var root = detailDocument.RootElement;
            if (TryGetProperty(root, "snapshot", out var snapshotElement))
            {
                var snapshotId = GetString(snapshotElement, "snapshotId");
                if (!string.IsNullOrWhiteSpace(snapshotId))
                {
                    segments.Add("恢复点 " + snapshotId);
                }
            }

            if (TryGetProperty(root, "request", out var requestElement))
            {
                var value = FirstNonEmpty(
                    GetString(requestElement, "commandLine"),
                    GetString(requestElement, "value"),
                    GetString(requestElement, "target"),
                    GetString(requestElement, "characterName"),
                    GetString(requestElement, "receiverName"));
                if (!string.IsNullOrWhiteSpace(value))
                {
                    segments.Add("请求对象 " + Shorten(value, 80));
                }
            }

            if (TryGetProperty(root, "result", out var resultElement))
            {
                var output = FirstNonEmpty(
                    GetString(resultElement, "output"),
                    GetString(resultElement, "reason"),
                    GetString(resultElement, "message"),
                    GetString(resultElement, "summary"));
                if (!string.IsNullOrWhiteSpace(output))
                {
                    segments.Add("结果 " + Shorten(output, 80));
                }
            }
        }

        using var diffDocument = TryParseJson(entry.Diff);
        if (diffDocument is not null)
        {
            var diffRoot = diffDocument.RootElement;
            var targetPlayerCount = GetInt(diffRoot, "targetPlayerCount");
            if (targetPlayerCount.HasValue)
            {
                segments.Add("触达玩家 " + targetPlayerCount.Value);
            }

            var parcelId = GetInt(diffRoot, "parcelId");
            if (parcelId.HasValue && parcelId.Value > 0)
            {
                segments.Add("补偿邮件 " + parcelId.Value);
            }

            var changed = GetBoolean(diffRoot, "changed");
            if (changed.HasValue)
            {
                segments.Add(changed.Value ? "已发生变更" : "未发生变更");
            }
        }

        if (string.Equals(entry.Result, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            var reason = NormalizeDisplayText(entry.Exception);
            if (!string.IsNullOrWhiteSpace(reason))
            {
                segments.Add("失败说明 " + Shorten(reason, 120));
            }
        }

        return string.Join("；", segments.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private static string BuildRequestSummary(OperationDefinition definition, JsonElement requestElement, string target)
    {
        return definition.ActionName switch
        {
            "SendGameServerAnnouncement" => BuildAnnouncementSummary(requestElement),
            "SendGameServerMailCompensation" => BuildMailCompensationSummary(requestElement),
            "KickGameServerPlayer" => "角色 " + FirstNonEmpty(GetString(requestElement, "characterName"), ExtractTargetTail(target)),
            "ChangeGameServerModeration" => BuildModerationSummary(requestElement),
            "ReloadGameServerScripts" => "请求重新加载受管 C# 脚本。",
            "ExecuteGameServerCommand" => "命令 " + FirstNonEmpty(GetString(requestElement, "commandLine"), ExtractTargetTail(target)),
            "UpdateGameServerGlobalDynamicVar" => "全局变量 " + ExtractTargetTail(target),
            "DeleteGameServerGlobalDynamicVar" => "删除全局变量 " + ExtractTargetTail(target),
            "UpdateGameServerMapDynamicVar" => "地图变量 " + ExtractMapVariableTail(target),
            "DeleteGameServerMapDynamicVar" => "删除地图变量 " + ExtractMapVariableTail(target),
            "UpdateGameServerPlayerDynamicVar" => "玩家变量 " + ExtractPlayerVariableTail(target),
            "DeleteGameServerPlayerDynamicVar" => "删除玩家变量 " + ExtractPlayerVariableTail(target),
            "UpdateGameServerGlobalValue" => "全局值 " + ExtractGlobalValueTail(target),
            "ControlGameServerRobotsKick" => "停止对象 " + FirstNonEmpty(GetString(requestElement, "target"), ExtractRobotTarget(target)),
            "ControlGameServerRobotsStart" => "补足上线 " + FirstNonEmpty(GetString(requestElement, "count"), ExtractRobotTarget(target)) + " 个对象。",
            "ControlGameServerRobotsReloadConfig" => "重载对象 " + FirstNonEmpty(GetString(requestElement, "target"), ExtractRobotTarget(target)) + " 的配置。",
            "ControlGameServerRobotsSaveStateSnapshot" => "保存当前假人运行态。",
            "ControlGameServerRobotsRestoreStateSnapshot" => "恢复最近一次假人运行态保存。",
            "CancelGameServerRobotTask" => "取消任务 " + FirstNonEmpty(GetString(requestElement, "taskId"), ExtractTargetTail(target)),
            "StartService" => "启动服务 " + ExtractTargetTail(target),
            "StopService" => "停止服务 " + ExtractTargetTail(target),
            "DeleteEnvirResource" => "删除 Envir 资源 " + FirstNonEmpty(GetString(requestElement, "relativePath"), ExtractTargetTail(target)),
            "ImportEnvirResources" => BuildEnvirImportSummary(requestElement, target),
            "RestoreConfigurationFileFromBackup" => "恢复配置文件 " + FirstNonEmpty(GetString(requestElement, "sourcePath"), ExtractTargetTail(target)),
            "RestoreConfigurationBatchFromBackup" => BuildConfigurationBatchRestoreSummary(requestElement, target),
            "RestoreBusinessDatabaseFromBackup" => "恢复业务数据库 " + FirstNonEmpty(GetString(requestElement, "backupPath"), ExtractTargetTail(target)),
            _ => NormalizeDisplayText(target)
        };
    }

    private static string BuildAnnouncementSummary(JsonElement requestElement)
    {
        var messageType = FirstNonEmpty(GetString(requestElement, "messageType"), "Notice");
        var preview = FirstNonEmpty(GetString(requestElement, "messagePreview"), GetString(requestElement, "message"));
        return string.IsNullOrWhiteSpace(preview)
            ? "公告类型 " + messageType
            : "公告类型 " + messageType + "，内容：" + Shorten(preview, 60);
    }

    private static string BuildMailCompensationSummary(JsonElement requestElement)
    {
        var receiverName = FirstNonEmpty(GetString(requestElement, "receiverName"), "未知角色");
        var gold = GetLong(requestElement, "gold");
        return gold.HasValue && gold.Value > 0
            ? "向 " + receiverName + " 发送邮件补偿，金币 " + gold.Value + "。"
            : "向 " + receiverName + " 发送邮件补偿。";
    }

    private static string BuildModerationSummary(JsonElement requestElement)
    {
        var operation = FirstNonEmpty(GetString(requestElement, "operation"), "未知操作");
        var target = FirstNonEmpty(GetString(requestElement, "target"), "未知对象");
        return operation + "：" + target;
    }

    private static string BuildEnvirImportSummary(JsonElement requestElement, string target)
    {
        var fileCount = GetInt(requestElement, "fileCount");
        var targetDirectory = FirstNonEmpty(GetString(requestElement, "targetDirectory"), ExtractTargetTail(target), "EnvirRoot");
        return fileCount.HasValue
            ? "导入 " + fileCount.Value + " 个 Envir 资源到 " + targetDirectory
            : "导入 Envir 资源到 " + targetDirectory;
    }

    private static string BuildConfigurationBatchRestoreSummary(JsonElement requestElement, string target)
    {
        var fileCount = GetInt(requestElement, "fileCount");
        var batchName = FirstNonEmpty(GetString(requestElement, "batchName"), ExtractTargetTail(target), "未命名批次");
        return fileCount.HasValue
            ? "批量恢复配置 " + fileCount.Value + " 个文件，批次 " + batchName
            : "批量恢复配置批次 " + batchName;
    }

    private static string TranslateAuditResult(string? value)
    {
        return NormalizeResultName(value);
    }

    private static string NormalizeResultName(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized switch
        {
            "Success" => "成功",
            "Failed" => "失败",
            "Warning" => "警告",
            "成功" => "成功",
            "失败" => "失败",
            "警告" => "警告",
            _ => string.IsNullOrWhiteSpace(normalized) ? "成功" : normalized
        };
    }

    private static string NormalizeQueryResult(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(normalized) ? string.Empty : NormalizeResultName(normalized);
    }

    private static string NormalizeStatus(string? value, string resultName)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return BuildDefaultStatus(resultName);
        }

        if (!ApprovalStatuses.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("旧流程状态不受支持: " + normalized);
        }

        return normalized;
    }

    private static string BuildDefaultStatus(string resultName)
    {
        return string.Equals(resultName, "失败", StringComparison.OrdinalIgnoreCase)
            ? "待重试"
            : "待核对";
    }

    private static int BuildDefaultPriority(OperationDefinition definition, string resultName, string? target)
    {
        var priority = definition.SourceName switch
        {
            RuntimeSourceName => 70,
            BackupRestoreSourceName => 70,
            ServiceSourceName => 65,
            GmSourceName => 60,
            EnvirSourceName => 60,
            RobotSourceName => 55,
            _ => 50
        };

        if (string.Equals(resultName, "失败", StringComparison.OrdinalIgnoreCase))
        {
            priority += 25;
        }

        if (definition.ActionName.Contains("Delete", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Restore", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Reload", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Command", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Moderation", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Kick", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("Stop", StringComparison.OrdinalIgnoreCase)
            || definition.ActionName.Contains("GlobalValue", StringComparison.OrdinalIgnoreCase))
        {
            priority += 10;
        }

        var normalizedTarget = (target ?? string.Empty).Trim();
        if (normalizedTarget.Contains(":all", StringComparison.OrdinalIgnoreCase)
            || normalizedTarget.EndsWith(":全部", StringComparison.OrdinalIgnoreCase))
        {
            priority += 5;
        }

        return Math.Clamp(priority, 0, 100);
    }

    private static bool IsClosedStatus(string status)
    {
        return string.Equals(status, "已核对", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "已关闭", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetStatusWeight(string status)
    {
        return status switch
        {
            "待重试" => 50,
            "待核对" => 45,
            "核对中" => 40,
            "已核对" => 10,
            "已关闭" => 5,
            _ => 20
        };
    }

    private static string NormalizeText(string? value, int maxLength, string parameterName)
    {
        var normalized = NormalizeDisplayText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(parameterName + " 不能为空。", parameterName);
        }

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(parameterName + " 长度不能超过 " + maxLength + "。", parameterName);
        }

        return normalized;
    }

    private static string NormalizeOptionalText(string? value, int maxLength, string parameterName)
    {
        var normalized = NormalizeDisplayText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(parameterName + " 长度不能超过 " + maxLength + "。", parameterName);
        }

        return normalized;
    }

    private static string NormalizeDisplayText(string? value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    private static bool Contains(string? source, string keyword)
    {
        return !string.IsNullOrWhiteSpace(source)
            && source.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            var normalized = NormalizeDisplayText(value);
            if (!string.IsNullOrWhiteSpace(normalized))
            {
                return normalized;
            }
        }

        return string.Empty;
    }

    private static string Shorten(string value, int maxLength)
    {
        var normalized = NormalizeDisplayText(value);
        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength] + "...";
    }

    private static JsonDocument? TryParseJson(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(value);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement property)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var candidate in element.EnumerateObject())
            {
                if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    property = candidate.Value;
                    return true;
                }
            }
        }

        property = default;
        return false;
    }

    private static string GetString(JsonElement element, string name)
    {
        return TryGetProperty(element, name, out var property)
            ? property.ValueKind switch
            {
                JsonValueKind.String => property.GetString() ?? string.Empty,
                JsonValueKind.Number => property.ToString(),
                JsonValueKind.True => bool.TrueString,
                JsonValueKind.False => bool.FalseString,
                _ => string.Empty
            }
            : string.Empty;
    }

    private static int? GetInt(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String
            && int.TryParse(property.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static long? GetLong(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String
            && long.TryParse(property.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static bool? GetBoolean(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.True)
        {
            return true;
        }

        if (property.ValueKind == JsonValueKind.False)
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.String
            && bool.TryParse(property.GetString(), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string ExtractTargetTail(string target)
    {
        var index = target.LastIndexOf(':');
        return index >= 0 && index + 1 < target.Length
            ? target[(index + 1)..]
            : target;
    }

    private static string ExtractMapVariableTail(string target)
    {
        var prefix = "GameSvr:MapVar:";
        var normalized = target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? target[prefix.Length..]
            : target;
        return normalized.Replace(":", " / ", StringComparison.Ordinal);
    }

    private static string ExtractPlayerVariableTail(string target)
    {
        var prefix = "GameSvr:PlayerVar:";
        var normalized = target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? target[prefix.Length..]
            : target;
        return normalized.Replace(":", " / ", StringComparison.Ordinal);
    }

    private static string ExtractGlobalValueTail(string target)
    {
        var prefix = "GameSvr:GlobalValue:";
        var normalized = target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? target[prefix.Length..]
            : target;
        return normalized.Replace(":", " / ", StringComparison.Ordinal);
    }

    private static string ExtractRobotTarget(string target)
    {
        var prefix = "GameSvr:Robots:";
        return target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? target[prefix.Length..]
            : target;
    }

    private sealed record OperationDefinition(string ActionName, string SourceName, string OperationName);
}
