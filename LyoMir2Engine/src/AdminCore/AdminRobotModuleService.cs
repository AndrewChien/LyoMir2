using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using AdminContracts;

namespace AdminCore;

public sealed class AdminRobotModuleService : IAdminRobotModuleService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> DispositionStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "待处理",
        "处理中",
        "待重试",
        "观察中",
        "已处理",
        "已关闭"
    };

    private static readonly HashSet<string> OperationBatchStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "待核对",
        "核对中",
        "待重试",
        "已核对",
        "已关闭"
    };

    private static readonly string[] ManagedConfigRelativePaths =
    {
        Path.Combine("Mir200", "Envir", "Robot.txt"),
        Path.Combine("Mir200", "Envir", "AutoLogin.txt"),
        Path.Combine("Mir200", "Envir", "BotAutoWearEquipments.txt"),
        Path.Combine("Mir200", "Envir", "BotNoAttackList.txt"),
        Path.Combine("Mir200", "Envir", "QuestDiary", "LEGM2.CC假人系统", "假人全局变量.txt")
    };

    private static readonly string[] ScriptRelativePaths =
    {
        Path.Combine("Mir200", "Envir", "CSharpScripts", "NPCs", "MarketDef", "OfflineRobotNpcPages.cs"),
        Path.Combine("Mir200", "Envir", "CSharpScripts", "NPCs", "MarketDef", "OfflineRobotOnlineNpcPages.cs"),
        Path.Combine("Mir200", "Envir", "CSharpScripts", "NPCs", "MarketDef", "OfflineRobotSettingsPages.cs"),
        Path.Combine("Mir200", "Envir", "CSharpScripts", "SystemScripts", "00Default", "OfflineRobotSupport.cs"),
        Path.Combine("Mir200", "Envir", "CSharpScripts", "SystemScripts", "00Default", "RobotManageHooks.cs")
    };

    private static readonly string[] RobotMapStrategyScriptPaths =
    {
        Path.Combine("Mir200", "Envir", "CSharpScripts", "SystemScripts", "00Default", "OfflineRobotSupport.cs"),
        Path.Combine("Mir200", "Envir", "CSharpScripts", "NPCs", "MarketDef", "OfflineRobotSettingsPages.cs")
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;
    private readonly SemaphoreSlim dispositionGate = new(1, 1);
    private readonly SemaphoreSlim operationBatchGate = new(1, 1);

    public AdminRobotModuleService(AdminProjectOptions options, IAdminBackupService backupService, IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public ValueTask<AdminRobotModuleOverviewDto> GetOverviewAsync(GameServerAdminRobotListDto? runtimeRobots = null, IReadOnlyList<AdminRuntimeSnapshotRecordDto>? recentSnapshots = null, IReadOnlyList<AdminAuditLogEntryDto>? recentAuditLogs = null, AdminRobotLatestSaveErrorDto? latestSaveError = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var managed = ManagedConfigRelativePaths
            .Select(path => BuildFileDto("配置文件", path, GetSourceKind(path), GetManagedNotes(path)))
            .ToArray();
        var robotIniRoots = new[]
        {
            Path.Combine(options.BuildRoot, "Mir200", "RobotIni"),
            Path.Combine(options.BuildRoot, "Mir200", "Envir", "RobotIni")
        };
        var robotIniFiles = robotIniRoots
            .Where(Directory.Exists)
            .SelectMany(root => Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path => BuildExistingFileDto(
                "RobotIni",
                path,
                "运行目录",
                "假人模板配置",
                Path.GetRelativePath(options.BuildRoot, path).Replace('\\', '/')))
            .ToArray();
        var scripts = ScriptRelativePaths
            .Select(path => BuildFileDto("C# 假人脚本", path, "运行脚本", "假人运行与配置相关脚本"))
            .ToArray();

        return ValueTask.FromResult(new AdminRobotModuleOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            ManagedConfigCount = managed.Length,
            ExistingConfigCount = managed.Count(item => item.Exists),
            RobotIniFileCount = robotIniFiles.Length,
            ScriptFileCount = scripts.Count(item => item.Exists),
            RuntimeLogPanel = BuildRuntimeLogPanel(runtimeRobots, recentSnapshots),
            ControlLogPanel = BuildControlLogPanel(recentAuditLogs),
            SaveAlertPanel = BuildSaveAlertPanel(recentAuditLogs, latestSaveError),
            UnifiedEventPanel = BuildUnifiedEventPanel(runtimeRobots, recentSnapshots, recentAuditLogs, latestSaveError),
            ConfigCenter = BuildConfigCenter(managed, robotIniFiles),
            ManagedConfigFiles = managed,
            RobotIniFiles = robotIniFiles,
            ScriptFiles = scripts
        });
    }

    public async ValueTask<AdminRobotRuntimeStateSnapshotDto> ReadRuntimeStateSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var path = AdminPathGuard.RequirePathUnderRoot(
            options.BuildRoot,
            Path.Combine(options.BuildRoot, "Mir200", "Envir", "CSharpRuntimeState", "robot-player-runtime-state.json"));
        if (!File.Exists(path))
        {
            return new AdminRobotRuntimeStateSnapshotDto
            {
                GeneratedAtUtc = now,
                StateFilePath = path,
                Exists = false,
                Diagnostics =
                [
                    "未发现假人运行态快照文件，当前无法生成快照字段对比。"
                ]
            };
        }

        try
        {
            var text = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var document = JsonSerializer.Deserialize<RobotRuntimeStateDocument>(text, JsonOptions);
            if (document is null)
            {
                return new AdminRobotRuntimeStateSnapshotDto
                {
                    GeneratedAtUtc = now,
                    StateFilePath = path,
                    Exists = true,
                    Diagnostics =
                    [
                        "假人运行态快照文件为空或无法解析为有效文档。"
                    ]
                };
            }

            var entries = (document.Robots ?? new List<RobotRuntimeStateEntry>())
                .Where(item => item is not null)
                .Select(item => new AdminRobotRuntimeStateEntryDto
                {
                    Source = CleanText(item.Source),
                    CharacterName = CleanText(item.CharacterName),
                    Account = CleanText(item.Account),
                    SessionId = item.SessionId,
                    MapName = CleanText(item.MapName),
                    X = item.X,
                    Y = item.Y,
                    Direction = item.Direction,
                    ConfigFileName = CleanText(item.ConfigFileName),
                    HeroConfigFileName = CleanText(item.HeroConfigFileName),
                    FilePath = CleanText(item.FilePath),
                    ConfigListFileName = CleanText(item.ConfigListFileName),
                    HeroConfigListFileName = CleanText(item.HeroConfigListFileName),
                    HasRuntimeState = item.HasRuntimeState,
                    HomeMap = CleanText(item.HomeMap),
                    HomeX = item.HomeX,
                    HomeY = item.HomeY,
                    ProtectStatus = item.ProtectStatus,
                    ManagedMapName = CleanText(item.ManagedMapName),
                    ProtectTargetX = item.ProtectTargetX,
                    ProtectTargetY = item.ProtectTargetY,
                    ProtectOK = item.ProtectOK,
                    GotoProtectXYCount = item.GotoProtectXYCount,
                    AIStarted = item.AIStarted,
                    Death = item.Death,
                    AutoRevivePending = item.AutoRevivePending,
                    AutoReviveCount = item.AutoReviveCount
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.CharacterName))
                .OrderBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Source, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var diagnostics = new List<string>
            {
                "已从 GameSvr 运行态快照文件读取 " + entries.Length + " 个假人对象，可与当前活动/队列字段进行只读对比。"
            };
            var duplicateCount = entries
                .GroupBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
                .Count(group => group.Count() > 1);
            if (duplicateCount > 0)
            {
                diagnostics.Add("快照中存在 " + duplicateCount + " 个重复角色名分组，对比时会优先使用同名最新条目。");
            }

            var createdAtUtc = document.CreatedUtc == default
                ? (DateTimeOffset?)null
                : new DateTimeOffset(DateTime.SpecifyKind(document.CreatedUtc, DateTimeKind.Utc));

            return new AdminRobotRuntimeStateSnapshotDto
            {
                GeneratedAtUtc = now,
                StateFilePath = path,
                Exists = true,
                Version = document.Version,
                CreatedAtUtc = createdAtUtc,
                EntryCount = entries.Length,
                ActiveSourceCount = entries.Count(item => string.Equals(item.Source, "active", StringComparison.OrdinalIgnoreCase)),
                QueuedSourceCount = entries.Count(item => string.Equals(item.Source, "queued", StringComparison.OrdinalIgnoreCase)),
                Diagnostics = diagnostics,
                Entries = entries
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AdminRobotRuntimeStateSnapshotDto
            {
                GeneratedAtUtc = now,
                StateFilePath = path,
                Exists = true,
                Diagnostics =
                [
                    "读取假人运行态快照失败: " + ex.Message
                ]
            };
        }
    }

    public async ValueTask<AdminTextFilePreviewDto> ReadPreviewAsync(string fullPath, CancellationToken cancellationToken = default)
    {
        var document = await ReadDocumentAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = document.Content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var take = Math.Min(lines.Length, 120);
        return new AdminTextFilePreviewDto
        {
            DisplayName = document.DisplayName,
            FullPath = document.FullPath,
            Exists = document.Exists,
            EncodingName = document.EncodingName,
            TotalLines = document.TotalLines,
            Truncated = lines.Length > take,
            ContentPreview = string.Join(Environment.NewLine, lines.Take(take))
        };
    }

    public async ValueTask<AdminTextFileDocumentDto> ReadDocumentAsync(string fullPath, CancellationToken cancellationToken = default)
    {
        var safePath = EnsureManagedRobotPath(fullPath);
        if (!File.Exists(safePath))
        {
            return new AdminTextFileDocumentDto
            {
                DisplayName = Path.GetFileName(safePath),
                FullPath = safePath,
                Exists = false,
                Editable = IsEditableRobotTextFile(safePath),
                EncodingName = "UTF-8",
                TotalLines = 0,
                Content = string.Empty
            };
        }

        var bytes = await File.ReadAllBytesAsync(safePath, cancellationToken).ConfigureAwait(false);
        var (text, encodingName) = DecodeText(bytes);
        return new AdminTextFileDocumentDto
        {
            DisplayName = Path.GetFileName(safePath),
            FullPath = safePath,
            Exists = true,
            Editable = IsEditableRobotTextFile(safePath),
            EncodingName = encodingName,
            TotalLines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Length,
            Content = text
        };
    }

    public async ValueTask<AdminStructuredTableDocumentDto> ReadStructuredAsync(string fullPath, CancellationToken cancellationToken = default)
    {
        var safePath = EnsureManagedRobotPath(fullPath);
        var fileName = Path.GetFileName(safePath);
        if (!File.Exists(safePath) || safePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminStructuredTableDocumentDto
            {
                DisplayName = fileName,
                Kind = string.Empty,
                Available = false
            };
        }

        var document = await ReadDocumentAsync(safePath, cancellationToken).ConfigureAwait(false);
        return BuildStructuredDocument(document);
    }

    public async ValueTask<AdminRobotModuleSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminRobotModuleSaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var safePath = EnsureManagedRobotPath(request.FullPath);
        if (!IsEditableRobotTextFile(safePath))
        {
            throw new InvalidOperationException("当前 robots 配置页仅开放文本配置文件和 RobotIni 模板编辑，C# 假人脚本仍保持只读预览。");
        }

        var existed = File.Exists(safePath);
        var oldText = existed ? await File.ReadAllTextAsync(safePath, cancellationToken).ConfigureAwait(false) : string.Empty;
        AdminBackupRecordDto? backup = null;
        if (existed)
        {
            backup = await backupService.BackupFileAsync(safePath, "robot-module-save", cancellationToken).ConfigureAwait(false);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(safePath) ?? options.BuildRoot);
        var newText = request.Content ?? string.Empty;
        var validationErrors = ValidateStructuredText(safePath, newText);
        if (validationErrors.Count > 0)
        {
            throw new InvalidOperationException("结构化校验失败: " + string.Join(" | ", validationErrors.Take(8)));
        }

        await File.WriteAllTextAsync(safePath, newText, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SaveRobotModuleFile",
            Target = safePath,
            Result = "Success",
            Detail = BuildSaveDetail(safePath, backup),
            BeforeSnapshot = BuildTextSnapshot(oldText),
            AfterSnapshot = BuildTextSnapshot(newText),
            Diff = BuildDiffSummary(oldText, newText)
        }, cancellationToken).ConfigureAwait(false);

        return new AdminRobotModuleSaveResultDto
        {
            DisplayName = Path.GetFileName(safePath),
            FullPath = safePath,
            CreatedNewFile = !existed,
            BackupPath = backup?.BackupPath,
            LineCount = newText.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Length,
            DiffSummary = BuildDiffSummary(oldText, newText)
        };
    }

    public async ValueTask<AdminRobotModuleSaveResultDto> SaveStructuredAsync(
        string actor,
        string? clientIp,
        AdminRobotStructuredSaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var text = request.Kind switch
        {
            "AutoLogin" => BuildAutoLoginText(request.Rows),
            "Robot" => BuildRobotText(request.Rows),
            "BotNoAttack" => BuildBotNoAttackText(request.Rows),
            "BotAutoWear" => BuildBotAutoWearText(request.Rows),
            "RobotGlobals" => BuildRobotGlobalsText(request.Rows),
            "RobotIni" => BuildRobotIniText(request.Rows),
            _ => throw new InvalidOperationException("当前文件类型尚未开放结构化直接保存。")
        };

        return await SaveAsync(
            actor,
            clientIp,
            new AdminRobotModuleSaveRequestDto
            {
                FullPath = request.FullPath,
                Content = text
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminRobotDispositionLedgerDto> GetDispositionLedgerAsync(CancellationToken cancellationToken = default)
    {
        var records = await ReadDispositionRecordsAsync(cancellationToken).ConfigureAwait(false);
        var latest = records
            .GroupBy(BuildDispositionKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .First())
            .OrderByDescending(item => GetDispositionStatusWeight(item.Status))
            .ThenByDescending(item => item.FollowUpAtUtc.HasValue && item.FollowUpAtUtc.Value < DateTimeOffset.UtcNow)
            .ThenByDescending(item => item.Priority)
            .ThenByDescending(item => item.UpdatedAtUtc)
            .Take(300)
            .ToArray();
        var openItems = latest.Where(item => !IsClosedDispositionStatus(item.Status)).ToArray();
        var now = DateTimeOffset.UtcNow;

        return new AdminRobotDispositionLedgerDto
        {
            GeneratedAtUtc = now,
            TotalHistoryCount = records.Count,
            ActiveRecordCount = openItems.Length,
            WaitingCount = openItems.Count(item => string.Equals(item.Status, "待处理", StringComparison.OrdinalIgnoreCase)),
            InProgressCount = openItems.Count(item => string.Equals(item.Status, "处理中", StringComparison.OrdinalIgnoreCase)),
            RetryCount = openItems.Count(item => string.Equals(item.Status, "待重试", StringComparison.OrdinalIgnoreCase)),
            ObservingCount = openItems.Count(item => string.Equals(item.Status, "观察中", StringComparison.OrdinalIgnoreCase)),
            ClosedCount = latest.Count(item => IsClosedDispositionStatus(item.Status)),
            OverdueCount = openItems.Count(item => item.FollowUpAtUtc.HasValue && item.FollowUpAtUtc.Value < now),
            Items = latest,
            RecentEvents = records
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .Take(80)
                .ToArray()
        };
    }

    public async ValueTask<AdminRobotDispositionRecordDto> UpsertDispositionAsync(
        string actor,
        string? clientIp,
        AdminRobotDispositionUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var objectKey = NormalizeDispositionText(request.ObjectKey, 160, nameof(request.ObjectKey));
        if (string.IsNullOrWhiteSpace(objectKey) || objectKey == "-")
        {
            throw new ArgumentException("处置对象不能为空。", nameof(request));
        }

        var lane = NormalizeDispositionText(request.Lane, 40, nameof(request.Lane));
        if (string.IsNullOrWhiteSpace(lane))
        {
            throw new ArgumentException("处置链路不能为空。", nameof(request));
        }

        var status = NormalizeDispositionStatus(request.Status);
        var now = DateTimeOffset.UtcNow;

        await dispositionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        AdminRobotDispositionRecordDto record;
        try
        {
            var records = await ReadDispositionRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var key = BuildDispositionKey(objectKey, lane);
            var previous = records
                .Where(item => string.Equals(BuildDispositionKey(item), key, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .FirstOrDefault();

            record = new AdminRobotDispositionRecordDto
            {
                DispositionId = string.IsNullOrWhiteSpace(previous?.DispositionId) ? Guid.NewGuid().ToString("N") : previous.DispositionId,
                Version = previous is null ? 1 : previous.Version + 1,
                CreatedAtUtc = previous?.CreatedAtUtc ?? now,
                UpdatedAtUtc = now,
                ObjectKey = objectKey,
                Lane = lane,
                Severity = NormalizeDispositionText(request.Severity, 20, nameof(request.Severity)),
                Status = status,
                Priority = Math.Max(0, request.Priority),
                Summary = NormalizeDispositionText(request.Summary, 500, nameof(request.Summary)),
                SuggestedAction = NormalizeDispositionText(request.SuggestedAction, 300, nameof(request.SuggestedAction)),
                Note = NormalizeDispositionText(request.Note, 1000, nameof(request.Note)),
                EvidenceSummary = NormalizeDispositionText(request.EvidenceSummary, 800, nameof(request.EvidenceSummary)),
                SourceSignature = NormalizeDispositionText(request.SourceSignature, 500, nameof(request.SourceSignature)),
                SourceOccurredAtUtc = request.SourceOccurredAtUtc?.ToUniversalTime(),
                FollowUpAtUtc = request.FollowUpAtUtc?.ToUniversalTime(),
                LastActor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim()
            };

            Directory.CreateDirectory(options.AuditLogRoot);
            var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(DispositionLedgerPath, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            dispositionGate.Release();
        }

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = now,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim(),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "UpdateRobotRecoveryDisposition",
            Target = "RobotRecoveryDisposition:" + lane + ":" + objectKey,
            Result = IsClosedDispositionStatus(status) ? "Closed" : "Open",
            Detail = JsonSerializer.Serialize(new
            {
                request,
                record
            }, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return record;
    }

    private string DispositionLedgerPath => Path.Combine(options.AuditLogRoot, "robot-recovery-dispositions.jsonl");

    private async ValueTask<IReadOnlyList<AdminRobotDispositionRecordDto>> ReadDispositionRecordsAsync(CancellationToken cancellationToken)
    {
        await dispositionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadDispositionRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            dispositionGate.Release();
        }
    }

    private async ValueTask<IReadOnlyList<AdminRobotDispositionRecordDto>> ReadDispositionRecordsUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(DispositionLedgerPath))
        {
            return Array.Empty<AdminRobotDispositionRecordDto>();
        }

        var result = new List<AdminRobotDispositionRecordDto>();
        var lines = await File.ReadAllLinesAsync(DispositionLedgerPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotDispositionRecordDto>(line, JsonOptions);
                if (record is not null && !string.IsNullOrWhiteSpace(record.ObjectKey) && !string.IsNullOrWhiteSpace(record.Lane))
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

    private static string BuildDispositionKey(AdminRobotDispositionRecordDto record)
    {
        return BuildDispositionKey(record.ObjectKey, record.Lane);
    }

    private static string BuildDispositionKey(string objectKey, string lane)
    {
        return objectKey.Trim() + "|" + lane.Trim();
    }

    private static string NormalizeDispositionStatus(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "待处理";
        }

        if (!DispositionStatuses.Contains(normalized))
        {
            throw new ArgumentException("处置状态不受支持: " + normalized);
        }

        return normalized;
    }

    private static string NormalizeDispositionText(string? value, int maxLength, string fieldName)
    {
        var normalized = (value ?? string.Empty)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(fieldName + " 长度不能超过 " + maxLength + " 个字符。");
        }

        return normalized;
    }

    private static bool IsClosedDispositionStatus(string status)
    {
        return string.Equals(status, "已处理", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "已关闭", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetDispositionStatusWeight(string status)
    {
        return status switch
        {
            "待处理" => 50,
            "待重试" => 45,
            "处理中" => 40,
            "观察中" => 30,
            "已处理" => 10,
            "已关闭" => 5,
            _ => 20
        };
    }

    public async ValueTask<AdminRobotOperationBatchLedgerDto> GetOperationBatchLedgerAsync(CancellationToken cancellationToken = default)
    {
        var records = await ReadOperationBatchRecordsAsync(cancellationToken).ConfigureAwait(false);
        var latest = records
            .GroupBy(BuildOperationBatchKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .First())
            .OrderByDescending(item => GetOperationBatchStatusWeight(item.Status))
            .ThenByDescending(item => item.FollowUpAtUtc.HasValue && item.FollowUpAtUtc.Value < DateTimeOffset.UtcNow)
            .ThenByDescending(item => item.Priority)
            .ThenByDescending(item => item.UpdatedAtUtc)
            .Take(500)
            .ToArray();
        var openItems = latest.Where(item => !IsClosedOperationBatchStatus(item.Status)).ToArray();
        var now = DateTimeOffset.UtcNow;

        return new AdminRobotOperationBatchLedgerDto
        {
            GeneratedAtUtc = now,
            TotalHistoryCount = records.Count,
            ActiveRecordCount = openItems.Length,
            ReviewCount = openItems.Count(item => string.Equals(item.Status, "待核对", StringComparison.OrdinalIgnoreCase)),
            InProgressCount = openItems.Count(item => string.Equals(item.Status, "核对中", StringComparison.OrdinalIgnoreCase)),
            RetryCount = openItems.Count(item => string.Equals(item.Status, "待重试", StringComparison.OrdinalIgnoreCase)),
            ClosedCount = latest.Count(item => IsClosedOperationBatchStatus(item.Status)),
            OverdueCount = openItems.Count(item => item.FollowUpAtUtc.HasValue && item.FollowUpAtUtc.Value < now),
            Items = latest,
            RecentEvents = records
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .Take(100)
                .ToArray()
        };
    }

    public async ValueTask<AdminRobotOperationBatchRecordDto> UpsertOperationBatchAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationBatchUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.AuditId <= 0)
        {
            throw new ArgumentException("批次记录 ID 必须大于 0。", nameof(request));
        }

        var status = NormalizeOperationBatchStatus(request.Status);
        var now = DateTimeOffset.UtcNow;
        var occurredAtUtc = request.OccurredAtUtc == default
            ? now
            : request.OccurredAtUtc.ToUniversalTime();

        await operationBatchGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        AdminRobotOperationBatchRecordDto record;
        try
        {
            var records = await ReadOperationBatchRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var key = BuildOperationBatchKey(request.AuditId);
            var previous = records
                .Where(item => string.Equals(BuildOperationBatchKey(item), key, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.UpdatedAtUtc)
                .ThenByDescending(item => item.Version)
                .FirstOrDefault();

            record = new AdminRobotOperationBatchRecordDto
            {
                BatchId = string.IsNullOrWhiteSpace(previous?.BatchId) ? "audit-" + request.AuditId : previous.BatchId,
                Version = previous is null ? 1 : previous.Version + 1,
                CreatedAtUtc = previous?.CreatedAtUtc ?? now,
                UpdatedAtUtc = now,
                AuditId = request.AuditId,
                OccurredAtUtc = occurredAtUtc,
                ActionName = NormalizeDispositionText(request.ActionName, 80, nameof(request.ActionName)),
                Target = NormalizeDispositionText(request.Target, 180, nameof(request.Target)),
                ResultName = NormalizeDispositionText(request.ResultName, 20, nameof(request.ResultName)),
                BatchKind = NormalizeDispositionText(request.BatchKind, 40, nameof(request.BatchKind)),
                Status = status,
                Priority = Math.Max(0, request.Priority),
                TotalItemCount = Math.Max(0, request.TotalItemCount),
                SuccessItemCount = Math.Max(0, request.SuccessItemCount),
                WarningItemCount = Math.Max(0, request.WarningItemCount),
                FailedItemCount = Math.Max(0, request.FailedItemCount),
                Summary = NormalizeDispositionText(request.Summary, 500, nameof(request.Summary)),
                Note = NormalizeDispositionText(request.Note, 1000, nameof(request.Note)),
                EvidenceSummary = NormalizeDispositionText(request.EvidenceSummary, 800, nameof(request.EvidenceSummary)),
                FollowUpAtUtc = request.FollowUpAtUtc?.ToUniversalTime(),
                LastActor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim()
            };

            Directory.CreateDirectory(options.AuditLogRoot);
            var line = JsonSerializer.Serialize(record, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(OperationBatchLedgerPath, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            operationBatchGate.Release();
        }

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = now,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim(),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "UpdateRobotOperationBatchStatus",
            Target = "RobotOperationBatch:" + request.AuditId,
            Result = IsClosedOperationBatchStatus(status) ? "Closed" : "Open",
            Detail = JsonSerializer.Serialize(new
            {
                request,
                record
            }, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return record;
    }

    private string OperationBatchLedgerPath => Path.Combine(options.AuditLogRoot, "robot-operation-batch-status.jsonl");

    private async ValueTask<IReadOnlyList<AdminRobotOperationBatchRecordDto>> ReadOperationBatchRecordsAsync(CancellationToken cancellationToken)
    {
        await operationBatchGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadOperationBatchRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            operationBatchGate.Release();
        }
    }

    private async ValueTask<IReadOnlyList<AdminRobotOperationBatchRecordDto>> ReadOperationBatchRecordsUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(OperationBatchLedgerPath))
        {
            return Array.Empty<AdminRobotOperationBatchRecordDto>();
        }

        var result = new List<AdminRobotOperationBatchRecordDto>();
        var lines = await File.ReadAllLinesAsync(OperationBatchLedgerPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotOperationBatchRecordDto>(line, JsonOptions);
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

    private static string BuildOperationBatchKey(AdminRobotOperationBatchRecordDto record)
    {
        return BuildOperationBatchKey(record.AuditId);
    }

    private static string BuildOperationBatchKey(long auditId)
    {
        return auditId.ToString();
    }

    private static string NormalizeOperationBatchStatus(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "待核对";
        }

        if (!OperationBatchStatuses.Contains(normalized))
        {
            throw new ArgumentException("批次状态不受支持: " + normalized);
        }

        return normalized;
    }

    private static bool IsClosedOperationBatchStatus(string status)
    {
        return string.Equals(status, "已核对", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "已关闭", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetOperationBatchStatusWeight(string status)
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

    private AdminRobotModuleFileDto BuildFileDto(string category, string relativePath, string sourceKind, string notes)
    {
        var fullPath = ResolveManagedPath(relativePath);
        return BuildExistingFileDto(category, fullPath, sourceKind, notes, relativePath.Replace('\\', '/'));
    }

    private static AdminRobotModuleFileDto BuildExistingFileDto(string category, string fullPath, string sourceKind, string notes, string? relativePathOverride = null)
    {
        var info = new FileInfo(fullPath);
        return new AdminRobotModuleFileDto
        {
            Category = category,
            DisplayName = info.Name,
            RelativePath = relativePathOverride ?? info.Name,
            FullPath = fullPath,
            SourceKind = sourceKind,
            Exists = info.Exists,
            SizeBytes = info.Exists ? info.Length : 0,
            LastModifiedUtc = info.Exists ? info.LastWriteTimeUtc : null,
            Notes = notes
        };
    }

    private static string GetSourceKind(string relativePath)
    {
        return "运行目录";
    }

    private static string GetManagedNotes(string relativePath)
    {
        return Path.GetFileName(relativePath) switch
        {
            "Robot.txt" => "假人脚本入口列表",
            "AutoLogin.txt" => "自动上线假人配置",
            "BotAutoWearEquipments.txt" => "自动穿戴配置",
            "BotNoAttackList.txt" => "不主动攻击名单",
            "假人全局变量.txt" => "假人全局变量",
            _ => "假人相关配置文件"
        };
    }

    private AdminRobotConfigCenterDto BuildConfigCenter(
        IReadOnlyList<AdminRobotModuleFileDto> managedFiles,
        IReadOnlyList<AdminRobotModuleFileDto> robotIniFiles)
    {
        var warnings = new List<string>();
        var autoLoginRows = ReadStructuredRows(managedFiles, "AutoLogin.txt", warnings);
        var robotRows = ReadStructuredRows(managedFiles, "Robot.txt", warnings);
        var botNoAttackRows = ReadStructuredRows(managedFiles, "BotNoAttackList.txt", warnings);
        var botAutoWearRows = ReadStructuredRows(managedFiles, "BotAutoWearEquipments.txt", warnings);
        var startPoints = ReadStartPoints(warnings);
        var mapStrategies = ReadMapStrategies(warnings);
        var mapCandidates = ReadMapCandidates(warnings);
        var globalSettings = ReadRobotGlobalSettings(warnings, mapCandidates);
        var mapLinkageSummary = BuildMapLinkageSummary(globalSettings);
        var autoLoginMapHealth = BuildAutoLoginMapHealth(accountPoolCount: autoLoginRows.Count, startPoints, warnings);

        var accountPool = autoLoginRows
            .Select(row => new AdminRobotAccountPoolEntryDto
            {
                CharacterName = row.Values.ElementAtOrDefault(0) ?? string.Empty,
                DisplayName = row.Values.ElementAtOrDefault(1) ?? string.Empty
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.CharacterName))
            .ToArray();
        var autoLoginNames = new HashSet<string>(
            accountPool.Select(item => item.CharacterName),
            StringComparer.OrdinalIgnoreCase);
        var scriptBindings = robotRows
            .Select(row => new AdminRobotScriptBindingDto
            {
                CharacterName = row.Values.ElementAtOrDefault(0) ?? string.Empty,
                ScriptFile = row.Values.ElementAtOrDefault(1) ?? string.Empty,
                InAutoLoginPool = autoLoginNames.Contains(row.Values.ElementAtOrDefault(0) ?? string.Empty)
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.CharacterName))
            .ToArray();
        var noAttackRules = botNoAttackRows
            .Select(row => new AdminRobotNoAttackRuleDto
            {
                TargetName = row.Values.ElementAtOrDefault(0) ?? string.Empty,
                Enabled = (row.Values.ElementAtOrDefault(1) ?? "1") != "0"
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.TargetName))
            .ToArray();
        var autoWearRules = botAutoWearRows
            .Select(row => new AdminRobotAutoWearRuleDto
            {
                Job = row.Values.ElementAtOrDefault(0) ?? string.Empty,
                ItemName = row.Values.ElementAtOrDefault(1) ?? string.Empty,
                Weight = int.TryParse(row.Values.ElementAtOrDefault(2), out var weight) ? weight : 0
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.ItemName))
            .ToArray();
        var strategyTemplates = robotIniFiles
            .Where(item => item.Exists)
            .Select(item => ParseRobotIniSummary(item.FullPath, warnings))
            .Where(item => item is not null)
            .Cast<AdminRobotStrategyTemplateDto>()
            .ToArray();
        var bindingHealth = BuildBindingHealth(accountPool, scriptBindings, robotIniFiles);
        var behaviorRuleHealth = BuildBehaviorRuleHealth(accountPool, strategyTemplates, autoWearRules, noAttackRules);
        var riskOverview = BuildRiskOverview(autoLoginMapHealth, bindingHealth, behaviorRuleHealth, mapLinkageSummary, mapCandidates);
        var logAlertSummary = BuildLogAlertSummary();

        return new AdminRobotConfigCenterDto
        {
            AccountPoolCount = accountPool.Length,
            NamePoolCount = accountPool.Count(item => !string.IsNullOrWhiteSpace(item.DisplayName)),
            ScriptBindingCount = scriptBindings.Length,
            NoAttackRuleCount = noAttackRules.Count(item => item.Enabled),
            AutoWearRuleCount = autoWearRules.Length,
            RobotStrategyTemplateCount = strategyTemplates.Length,
            StartPointCount = startPoints.Length,
            RandomMapCount = mapStrategies.Length,
            GlobalSettingCount = globalSettings.Length,
            StrategyHighlights = BuildStrategyHighlights(accountPool, scriptBindings, strategyTemplates, autoWearRules, noAttackRules, startPoints, mapStrategies, globalSettings),
            Warnings = warnings.Distinct(StringComparer.OrdinalIgnoreCase).Take(16).ToArray(),
            AccountPool = accountPool,
            ScriptBindings = scriptBindings,
            StrategyTemplates = strategyTemplates,
            AutoWearRules = autoWearRules,
            NoAttackRules = noAttackRules,
            StartPoints = startPoints,
            MapStrategies = mapStrategies,
            GlobalSettings = globalSettings,
            MapGroupingSummary = BuildMapGroupingSummary(globalSettings, mapStrategies),
            MapPoolSummary = BuildMapPoolSummary(startPoints, mapStrategies, globalSettings, mapCandidates),
            MapLinkageSummary = mapLinkageSummary,
            AutoLoginMapHealth = autoLoginMapHealth,
            BindingHealth = bindingHealth,
            BehaviorRuleHealth = behaviorRuleHealth,
            RiskOverview = riskOverview,
            LogAlertSummary = logAlertSummary
        };
    }

    private IReadOnlyList<AdminStructuredTableRowDto> ReadStructuredRows(
        IReadOnlyList<AdminRobotModuleFileDto> managedFiles,
        string fileName,
        IList<string> warnings)
    {
        var file = managedFiles
            .Where(item => string.Equals(item.DisplayName, fileName, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.Exists)
            .ThenBy(item => item.SourceKind, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (file is null || !file.Exists)
        {
            warnings.Add(fileName + " 当前未发现，相关配置池摘要不可用。");
            return Array.Empty<AdminStructuredTableRowDto>();
        }

        try
        {
            var document = ReadDocumentAsync(file.FullPath).AsTask().GetAwaiter().GetResult();
            var structured = BuildStructuredDocument(document);
            foreach (var warning in structured.Warnings.Take(8))
            {
                warnings.Add(fileName + ": " + warning);
            }

            return structured.Rows;
        }
        catch (Exception ex)
        {
            warnings.Add(fileName + " 解析失败: " + ex.Message);
            return Array.Empty<AdminStructuredTableRowDto>();
        }
    }

    private AdminRobotStrategyTemplateDto? ParseRobotIniSummary(string fullPath, IList<string> warnings)
    {
        try
        {
            var text = File.Exists(fullPath)
                ? DecodeText(File.ReadAllBytes(fullPath)).Text
                : string.Empty;
            var info = ParseIniSection(text, "Info");
            var useItems = ParseIniSection(text, "UseItems");
            var job = info.TryGetValue("Job", out var rawJob) ? DescribeJob(rawJob) : "战士";
            var gender = DescribeGender(info.TryGetValue("Gender", out var rawGender) ? rawGender : "0");
            var useSkills = SplitList(info.TryGetValue("UseSkill", out var useSkill) ? useSkill : string.Empty);
            var initItems = SplitList(info.TryGetValue("InitItems", out var initItemText) ? initItemText : string.Empty);
            var defaultEquipments = useItems
                .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .Select(pair => pair.Value.Trim())
                .Where(value => value.Length > 0)
                .ToArray();
            return new AdminRobotStrategyTemplateDto
            {
                FileName = Path.GetFileName(fullPath),
                RelativePath = Path.GetRelativePath(options.BuildRoot, fullPath).Replace('\\', '/'),
                Job = job,
                Gender = gender,
                Level = TryParseInt(info.TryGetValue("Level", out var rawLevel) ? rawLevel : "1", 1),
                ProtectMode = TryParseBool(info.TryGetValue("ProtectStatus", out var rawProtect) ? rawProtect : "0"),
                AttackMode = DescribeAttackMode(TryParseInt(info.TryGetValue("AttatckMode", out var rawAttackMode) ? rawAttackMode : "6", 6)),
                SkillCount = useSkills.Length,
                InitItemCount = initItems.Length,
                DefaultEquipmentCount = defaultEquipments.Length,
                UseSkills = useSkills,
                InitItems = initItems,
                DefaultEquipments = defaultEquipments,
                Diagnostics = BuildRobotIniDiagnostics(info)
            };
        }
        catch (Exception ex)
        {
            warnings.Add(Path.GetFileName(fullPath) + " 模板摘要解析失败: " + ex.Message);
            return null;
        }
    }

    private static IReadOnlyList<string> BuildStrategyHighlights(
        IReadOnlyList<AdminRobotAccountPoolEntryDto> accountPool,
        IReadOnlyList<AdminRobotScriptBindingDto> scriptBindings,
        IReadOnlyList<AdminRobotStrategyTemplateDto> strategyTemplates,
        IReadOnlyList<AdminRobotAutoWearRuleDto> autoWearRules,
        IReadOnlyList<AdminRobotNoAttackRuleDto> noAttackRules,
        IReadOnlyList<AdminRobotStartPointDto> startPoints,
        IReadOnlyList<AdminRobotMapStrategyDto> mapStrategies,
        IReadOnlyList<AdminRobotGlobalSettingDto> globalSettings)
    {
        var highlights = new List<string>
        {
            "账号池 " + accountPool.Count + " 项，名称池 " + accountPool.Count(item => !string.IsNullOrWhiteSpace(item.DisplayName)) + " 项。",
            "脚本绑定 " + scriptBindings.Count + " 项，其中 " + scriptBindings.Count(item => item.InAutoLoginPool) + " 项已进入 AutoLogin 池。",
            "自动穿戴规则 " + autoWearRules.Count + " 项，禁止主动攻击名单 " + noAttackRules.Count(item => item.Enabled) + " 项。",
            "出生点 " + startPoints.Count + " 项，脚本化地图策略 " + mapStrategies.Count + " 项，全局策略变量 " + globalSettings.Count + " 项。"
        };

        if (strategyTemplates.Count > 0)
        {
            var topJobs = strategyTemplates
                .GroupBy(item => item.Job)
                .OrderByDescending(group => group.Count())
                .Take(3)
                .Select(group => group.Key + " " + group.Count() + " 份");
            highlights.Add("RobotIni 模板 " + strategyTemplates.Count + " 份，职业分布: " + string.Join("、", topJobs) + "。");
        }
        else
        {
            highlights.Add("RobotIni 模板尚未落地到运行目录，行为策略总览当前只能展示文本配置池。");
        }

        return highlights;
    }

    private static AdminRobotLogAlertSummaryDto BuildLogAlertSummary()
    {
        var diagnostics = new List<string>
        {
            "当前已接入运行态控制页，可查看活动假人、待上线队列、假人详情、AI 配置重载以及状态快照保存/恢复入口。",
            "当前 robots 配置页已经能提前识别账号池绑定、出生点地图、地图策略链路和行为规则覆盖风险，可用于排查“为什么假人没有真正跑起来”。",
            "当前“最后行为”仍主要依赖运行态详情摘要，没有独立的 AI Tick / 行为流水页，因此还不能替代真正的行为日志。",
            "死亡复活日志、回收日志和保存失败告警目前仍未形成独立后台列表或告警中心，异常更多还是通过运行态现象和人工重载来发现。",
            "这意味着后台已经具备运行态快照与配置重载能力，但日志反推策略和失败告警闭环仍未完整迁移。"
        };

        return new AdminRobotLogAlertSummaryDto
        {
            HasRuntimeControlEntry = true,
            HasRobotDetailView = true,
            HasReloadConfigEntry = true,
            HasStateSnapshotEntry = true,
            HasStateRestoreEntry = true,
            HasBehaviorLogPage = false,
            HasDeathReviveLogPage = false,
            HasRecycleLogPage = false,
            HasSaveFailureAlertPage = false,
            Diagnostics = diagnostics
        };
    }

    private static AdminRobotRuntimeLogPanelDto BuildRuntimeLogPanel(GameServerAdminRobotListDto? runtimeRobots, IReadOnlyList<AdminRuntimeSnapshotRecordDto>? recentSnapshots)
    {
        if (runtimeRobots is null)
        {
            return new AdminRobotRuntimeLogPanelDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Diagnostics =
                [
                    "当前尚未加载运行态假人列表，因此无法生成行为日志、复活状态和配置加载异常摘要。"
                ]
            };
        }

        var active = runtimeRobots.Active ?? Array.Empty<GameServerAdminActiveRobotDto>();
        var queued = runtimeRobots.Queued ?? Array.Empty<GameServerAdminQueuedRobotDto>();
        var snapshots = recentSnapshots ?? Array.Empty<AdminRuntimeSnapshotRecordDto>();

        var configFailures = active
            .Where(item => !item.AiConfigLoaded || !string.IsNullOrWhiteSpace(item.AiConfigLoadMessage))
            .Select(item => new AdminRobotRuntimeLogEntryDto
            {
                CharacterName = item.CharacterName,
                Account = item.Account,
                MapName = item.MapName,
                Category = item.AiConfigLoaded ? "配置告警" : "配置失败",
                Summary = string.IsNullOrWhiteSpace(item.AiConfigResolvedFileName) ? "未解析到 AI 配置模板。" : "AI 配置: " + item.AiConfigResolvedFileName,
                Detail = string.IsNullOrWhiteSpace(item.AiConfigLoadMessage) ? "当前未提供更详细的加载消息。" : item.AiConfigLoadMessage.Trim()
            })
            .Take(20)
            .ToArray();

        var autoReviveEntries = active
            .Where(item => item.AutoRevivePending || item.AutoReviveCount > 0)
            .Select(item => new AdminRobotRuntimeLogEntryDto
            {
                CharacterName = item.CharacterName,
                Account = item.Account,
                MapName = item.MapName,
                Category = item.AutoRevivePending ? "待复活" : "已触发复活",
                Summary = "自动复活计数: " + item.AutoReviveCount,
                Detail = item.AutoRevivePending
                    ? "当前仍处于自动复活等待阶段，可结合运行态详情继续排查。"
                    : "当前已记录自动复活次数，可用于识别高频死亡或回点异常。"
            })
            .OrderByDescending(item => item.Detail, StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToArray();

        var reviveRecoveryEntries = active
            .Where(item => item.AutoRevivePending
                || item.AutoReviveCount > 0
                || item.CharacterStateRestored
                || (item.ProtectStatus && !item.ProtectOk)
                || item.GotoProtectXYCount > 0)
            .Select(item => new AdminRobotRuntimeLogEntryDto
            {
                CharacterName = item.CharacterName,
                Account = item.Account,
                MapName = item.MapName,
                Category = BuildReviveRecoveryCategory(item),
                Summary = BuildReviveRecoverySummary(item),
                Detail = BuildReviveRecoveryDetail(item)
            })
            .Take(20)
            .ToArray();

        var behaviorEntries = active
            .Where(item => !string.IsNullOrWhiteSpace(item.AiConfigLoadMessage)
                || item.AutoReviveCount > 0
                || item.CharacterStateRestored
                || item.ProtectStatus
                || !string.IsNullOrWhiteSpace(item.ManagedMapName))
            .Select(item => new AdminRobotRuntimeLogEntryDto
            {
                CharacterName = item.CharacterName,
                Account = item.Account,
                MapName = item.MapName,
                Category = "行为摘要",
                Summary = item.CharacterStateRestored ? "已从运行态快照恢复。" : "当前运行中。",
                Detail = BuildRobotBehaviorDetail(item)
            })
            .Take(20)
            .ToArray();

        var aiStatusSummaries = active
            .GroupBy(BuildRobotAiStatusLabel, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var sample = group.First();
                return new AdminRobotRuntimeAiStatusSummaryDto
                {
                    Status = group.Key,
                    RobotCount = group.Count(),
                    WarningCount = group.Count(item => !item.AiConfigLoaded || !item.ProtectOk || item.AutoRevivePending),
                    SampleCharacterName = sample.CharacterName,
                    SampleMapName = sample.MapName,
                    SampleDetail = BuildRobotBehaviorDetail(sample)
                };
            })
            .OrderByDescending(item => item.WarningCount)
            .ThenByDescending(item => item.RobotCount)
            .ThenBy(item => item.Status, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var targetSummaries = active
            .GroupBy(item => string.IsNullOrWhiteSpace(item.ManagedMapName) ? item.MapName : item.ManagedMapName, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var sample = group.First();
                return new AdminRobotRuntimeTargetSummaryDto
                {
                    Target = group.Key,
                    RobotCount = group.Count(),
                    ProtectOfftrackCount = group.Count(item => item.ProtectStatus && !item.ProtectOk),
                    AutoRevivePendingCount = group.Count(item => item.AutoRevivePending),
                    RestoredCount = group.Count(item => item.CharacterStateRestored),
                    SampleCharacterName = sample.CharacterName,
                    SampleDetail = BuildRobotBehaviorDetail(sample)
                };
            })
            .OrderByDescending(item => item.ProtectOfftrackCount)
            .ThenByDescending(item => item.AutoRevivePendingCount)
            .ThenByDescending(item => item.RestoredCount)
            .ThenByDescending(item => item.RobotCount)
            .ThenBy(item => item.Target, StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToArray();

        var activeRobotEntries = active
            .Select(item => new AdminRobotRuntimeActiveRobotEntryDto
            {
                CharacterName = item.CharacterName,
                Account = item.Account,
                MapName = item.MapName,
                X = item.X,
                Y = item.Y,
                AiStatus = BuildRobotAiStatusLabel(item),
                CurrentTarget = BuildRobotCurrentTarget(item),
                LastBehavior = item.CharacterStateRestored ? "已从快照恢复后继续运行" : BuildRobotLastBehavior(item),
                ConfigFileName = item.ConfigFileName,
                AiConfigFileName = item.AiConfigResolvedFileName,
                RuntimeFlags = BuildRobotRuntimeFlags(item)
            })
            .OrderBy(item => item.AiStatus, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.MapName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
            .Take(40)
            .ToArray();

        var snapshotEntries = snapshots
            .Where(item => string.Equals(item.Category, "RobotControl", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(12)
            .Select(item => new AdminRobotRuntimeSnapshotEntryDto
            {
                CreatedAtUtc = item.CreatedAtUtc,
                Action = item.Action,
                Target = item.Target,
                Actor = item.Actor,
                SnapshotId = item.SnapshotId
            })
            .ToArray();

        var diagnostics = new List<string>
        {
            "当前面板基于运行态假人列表和最近运行态快照生成，用于先补齐可浏览的事件与异常摘要，而不是声称已经有完整逐条日志。",
            "配置加载异常优先根据 AI 配置加载结果和加载消息归纳，便于识别模板缺失、字段降级或热重载未生效。",
            "死亡复活和运行态恢复目前先通过自动复活计数、待复活状态、回守护点进度以及运行态恢复标记汇总展示，尚不是逐次事件回放。"
        };

        if (snapshotEntries.Length == 0)
        {
            diagnostics.Add("最近未发现 RobotControl 类运行态快照，保存/恢复/重载等控制动作当前无法在该面板回看。");
        }

        return new AdminRobotRuntimeLogPanelDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            ActiveRobotCount = active.Count,
            QueuedRobotCount = queued.Count,
            ConfigLoadFailedCount = configFailures.Length,
            AutoRevivePendingCount = active.Count(item => item.AutoRevivePending),
            RuntimeStateRestoredCount = active.Count(item => item.CharacterStateRestored),
            RecentSnapshotCount = snapshotEntries.Length,
            Diagnostics = diagnostics,
            ConfigLoadFailures = configFailures,
            AutoReviveEntries = autoReviveEntries,
            ReviveRecoveryEntries = reviveRecoveryEntries,
            BehaviorEntries = behaviorEntries,
            AiStatusSummaries = aiStatusSummaries,
            TargetSummaries = targetSummaries,
            ActiveRobotEntries = activeRobotEntries,
            RecentSnapshots = snapshotEntries
        };
    }

    private static string BuildRobotAiStatusLabel(GameServerAdminActiveRobotDto item)
    {
        if (!item.AiStarted)
        {
            return "AI 未启动";
        }

        if (!item.AiConfigLoaded)
        {
            return "AI 配置失败";
        }

        if (!string.IsNullOrWhiteSpace(item.AiConfigLoadMessage))
        {
            return "AI 配置告警";
        }

        if (item.AutoRevivePending)
        {
            return "等待复活";
        }

        if (item.CharacterStateRestored)
        {
            return "恢复运行态";
        }

        if (item.ProtectStatus && !item.ProtectOk)
        {
            return "守护偏移";
        }

        if (item.ProtectStatus)
        {
            return "守护运行";
        }

        return "正常运行";
    }

    private static string BuildRobotBehaviorDetail(GameServerAdminActiveRobotDto item)
    {
        var parts = new List<string>();
        if (item.CharacterStateRestored)
        {
            parts.Add("本次启动已恢复历史运行态");
        }

        if (item.ProtectStatus)
        {
            parts.Add("守护模式开启");
        }

        if (!string.IsNullOrWhiteSpace(item.ManagedMapName))
        {
            parts.Add("管理地图: " + item.ManagedMapName);
        }

        if (item.AutoReviveCount > 0)
        {
            parts.Add("已自动复活 " + item.AutoReviveCount + " 次");
        }

        if (!string.IsNullOrWhiteSpace(item.AiConfigResolvedFileName))
        {
            parts.Add("配置模板: " + item.AiConfigResolvedFileName);
        }

        return parts.Count == 0 ? "当前未提取到更多运行态摘要。": string.Join(" | ", parts);
    }

    private static string BuildRobotCurrentTarget(GameServerAdminActiveRobotDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.ManagedMapName))
        {
            return item.ManagedMapName;
        }

        if (item.ProtectStatus)
        {
            return item.MapName + " (" + item.ProtectTargetX + "," + item.ProtectTargetY + ")";
        }

        return item.MapName;
    }

    private static string BuildRobotLastBehavior(GameServerAdminActiveRobotDto item)
    {
        if (item.AutoRevivePending)
        {
            return "等待自动复活";
        }

        if (!item.AiConfigLoaded)
        {
            return "AI 配置加载失败";
        }

        if (!string.IsNullOrWhiteSpace(item.AiConfigLoadMessage))
        {
            return "AI 配置告警后运行";
        }

        if (item.ProtectStatus && !item.ProtectOk)
        {
            return "守护点回归中";
        }

        if (item.ProtectStatus)
        {
            return "守护点巡航";
        }

        if (item.GotoProtectXYCount > 0)
        {
            return "已发生守护点回归";
        }

        return "常规运行";
    }

    private static string BuildRobotRuntimeFlags(GameServerAdminActiveRobotDto item)
    {
        var flags = new List<string>();
        if (item.CharacterStateRestored)
        {
            flags.Add("恢复态");
        }

        if (item.AutoRevivePending)
        {
            flags.Add("待复活");
        }

        if (item.AutoReviveCount > 0)
        {
            flags.Add("复活" + item.AutoReviveCount + "次");
        }

        if (item.ProtectStatus)
        {
            flags.Add(item.ProtectOk ? "守护正常" : "守护偏移");
        }

        if (!item.AiStarted)
        {
            flags.Add("AI未启动");
        }

        return flags.Count == 0 ? "-" : string.Join(" | ", flags);
    }

    private static string BuildReviveRecoveryCategory(GameServerAdminActiveRobotDto item)
    {
        if (item.AutoRevivePending)
        {
            return "待复活";
        }

        if (item.AutoReviveCount > 0)
        {
            return "已自动复活";
        }

        if (item.CharacterStateRestored)
        {
            return "状态恢复";
        }

        if (item.ProtectStatus && !item.ProtectOk)
        {
            return "回守护点";
        }

        return "恢复线索";
    }

    private static string BuildReviveRecoverySummary(GameServerAdminActiveRobotDto item)
    {
        if (item.AutoRevivePending)
        {
            return "当前仍在等待自动复活。";
        }

        if (item.AutoReviveCount > 0)
        {
            return "累计自动复活 " + item.AutoReviveCount + " 次。";
        }

        if (item.CharacterStateRestored)
        {
            return "当前角色数据来自运行态恢复。";
        }

        if (item.ProtectStatus && !item.ProtectOk)
        {
            return "当前未回到守护点。";
        }

        return "存在恢复或回点线索。";
    }

    private static string BuildReviveRecoveryDetail(GameServerAdminActiveRobotDto item)
    {
        var parts = new List<string>();
        if (item.AutoRevivePending)
        {
            parts.Add("自动复活挂起中");
        }

        if (item.AutoReviveCount > 0)
        {
            parts.Add("自动复活计数=" + item.AutoReviveCount);
        }

        if (item.CharacterStateRestored)
        {
            parts.Add("已从运行态快照恢复");
        }

        if (item.ProtectStatus)
        {
            parts.Add(item.ProtectOk
                ? "守护点已命中"
                : "守护点未命中，回点累计=" + item.GotoProtectXYCount);
        }

        return parts.Count == 0 ? "当前未提取到更多恢复线索。": string.Join(" | ", parts);
    }

    private static AdminRobotControlLogPanelDto BuildControlLogPanel(IReadOnlyList<AdminAuditLogEntryDto>? recentAuditLogs)
    {
        if (recentAuditLogs is null)
        {
            return new AdminRobotControlLogPanelDto
            {
                Diagnostics =
                [
                    "当前尚未加载结果区，因此无法生成假人运行控制动作日志。"
                ]
            };
        }

        var entries = recentAuditLogs
            .Where(item => item.Target.StartsWith("GameSvr:Robots:", StringComparison.OrdinalIgnoreCase)
                || item.Action.StartsWith("ControlGameServerRobots", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(30)
            .Select(item => new AdminRobotControlLogEntryDto
            {
                OccurredAtUtc = item.OccurredAtUtc,
                Action = item.Action,
                Target = item.Target,
                Actor = item.Actor,
                Result = item.Result,
                Detail = BuildAuditDetail(item)
            })
            .ToArray();
        var ghostEntries = entries
            .Where(item => item.Target.Contains("Kick", StringComparison.OrdinalIgnoreCase)
                || item.Detail.Contains("Ghost", StringComparison.OrdinalIgnoreCase)
                || item.Detail.Contains("ghost", StringComparison.OrdinalIgnoreCase)
                || item.Detail.Contains("跳过", StringComparison.OrdinalIgnoreCase))
            .Take(20)
            .ToArray();

        var diagnostics = new List<string>
        {
            "该面板直接基于后台结果区筛出假人控制动作，当前可回看启动、踢出、重载配置、保存运行态快照和恢复运行态等操作。",
            "它已经比单纯的摘要面板更接近逐条日志，但目前仍主要覆盖后台控制动作，不包含 AI Tick 或逐次死亡复活的完整流水。",
            "Ghost 回收已在 GameSvr 假人事件缓冲记录逐次结果，恢复与异常处置页会读取扫描、移除、保存、网关关闭和跨服通知等步骤。"
        };

        if (entries.Length == 0)
        {
            diagnostics.Add("最近结果区中尚未发现假人控制动作记录。");
        }

        return new AdminRobotControlLogPanelDto
        {
            TotalCount = entries.Length,
            GhostRelatedCount = ghostEntries.Length,
            Diagnostics = diagnostics,
            Entries = entries,
            GhostEntries = ghostEntries
        };
    }

    private static string BuildAuditDetail(AdminAuditLogEntryDto item)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(item.Detail))
        {
            parts.Add(item.Detail.Trim());
        }

        if (!string.IsNullOrWhiteSpace(item.Exception))
        {
            parts.Add("异常: " + item.Exception.Trim());
        }

        if (!string.IsNullOrWhiteSpace(item.Diff))
        {
            parts.Add(item.Diff.Trim());
        }

        return parts.Count == 0 ? "-" : string.Join(" | ", parts);
    }

    private static string BuildSaveAlertSummary(AdminAuditLogEntryDto item)
    {
        if (item.Target.Contains("StateSnapshot", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(item.Exception)
                ? "运行态快照结果包含警告或错误摘要。"
                : "运行态快照保存失败或包含异常说明。";
        }

        if (item.Target.Contains("StateRestore", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(item.Exception)
                ? "运行态恢复结果包含警告或错误摘要。"
                : "运行态恢复失败或包含异常说明。";
        }

        if (item.Target.Contains("Reload", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(item.Exception)
                ? "重载配置结果包含警告或错误摘要。"
                : "重载配置失败或包含异常说明。";
        }

        if (item.Target.Contains("Kick", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(item.Exception)
                ? "回收或踢出结果包含警告或错误摘要。"
                : "回收或踢出失败或包含异常说明。";
        }

        return string.IsNullOrWhiteSpace(item.Exception)
            ? "运行控制结果包含警告或错误摘要。"
            : "运行控制结果包含失败原因或异常说明。";
    }

    private static AdminRobotSaveAlertPanelDto BuildSaveAlertPanel(IReadOnlyList<AdminAuditLogEntryDto>? recentAuditLogs, AdminRobotLatestSaveErrorDto? latestSaveError)
    {
        var entries = new List<AdminRobotSaveAlertEntryDto>();

        if (latestSaveError is not null && !string.IsNullOrWhiteSpace(latestSaveError.Detail))
        {
            entries.Add(new AdminRobotSaveAlertEntryDto
            {
                OccurredAtUtc = latestSaveError.OccurredAtUtc,
                Source = latestSaveError.Source,
                Target = string.IsNullOrWhiteSpace(latestSaveError.Target) ? "当前编辑会话" : latestSaveError.Target,
                Severity = "错误",
                Summary = string.IsNullOrWhiteSpace(latestSaveError.Summary) ? "最近一次 robots 配置保存失败。" : latestSaveError.Summary,
                Detail = latestSaveError.Detail.Trim()
            });
        }

        if (recentAuditLogs is not null)
        {
            entries.AddRange(recentAuditLogs
                .Where(item => item.Target.StartsWith("GameSvr:Robots:", StringComparison.OrdinalIgnoreCase)
                    && (!string.IsNullOrWhiteSpace(item.Exception)
                        || (!string.IsNullOrWhiteSpace(item.Detail) && item.Detail.Contains("Warnings", StringComparison.OrdinalIgnoreCase))
                        || (!string.IsNullOrWhiteSpace(item.Detail) && item.Detail.Contains("Errors", StringComparison.OrdinalIgnoreCase))))
                .OrderByDescending(item => item.OccurredAtUtc)
                .Take(20)
                .Select(item => new AdminRobotSaveAlertEntryDto
                {
                    OccurredAtUtc = item.OccurredAtUtc,
                    Source = item.Action,
                    Target = item.Target,
                    Severity = string.IsNullOrWhiteSpace(item.Exception) ? "警告" : "错误",
                    Summary = BuildSaveAlertSummary(item),
                    Detail = BuildAuditDetail(item)
                }));
        }

        var diagnostics = new List<string>
        {
            "当前告警面板已细分 robots 配置页文本保存失败、结构化保存失败，以及运行控制记录中的状态快照、状态恢复、重载配置和回收相关失败来源。",
            "它用于先补齐保存失败与运行控制失败的可观察告警，但还没有形成持续告警中心、未读状态和自动清理策略。"
        };

        if (entries.Count == 0)
        {
            diagnostics.Add("最近未发现可提取的保存失败或运行控制告警。");
        }

        return new AdminRobotSaveAlertPanelDto
        {
            AlertCount = entries.Count,
            Diagnostics = diagnostics,
            Entries = entries.OrderByDescending(item => item.OccurredAtUtc).Take(20).ToArray()
        };
    }

    private static AdminRobotUnifiedEventPanelDto BuildUnifiedEventPanel(
        GameServerAdminRobotListDto? runtimeRobots,
        IReadOnlyList<AdminRuntimeSnapshotRecordDto>? recentSnapshots,
        IReadOnlyList<AdminAuditLogEntryDto>? recentAuditLogs,
        AdminRobotLatestSaveErrorDto? latestSaveError)
    {
        var entries = new List<AdminRobotUnifiedEventEntryDto>();

        if (runtimeRobots is not null)
        {
            foreach (var item in runtimeRobots.Active.Where(item => item.AutoRevivePending || item.AutoReviveCount > 0 || item.CharacterStateRestored || (item.ProtectStatus && !item.ProtectOk)).Take(20))
            {
                entries.Add(new AdminRobotUnifiedEventEntryDto
                {
                    OccurredAtUtc = runtimeRobots.GeneratedAtUtc,
                    Stage = "恢复阶段",
                    Category = "恢复线索",
                    Source = item.CharacterName,
                    Target = item.MapName,
                    Severity = item.AutoRevivePending ? "警告" : "信息",
                    Summary = BuildReviveRecoverySummary(item),
                    Detail = BuildReviveRecoveryDetail(item)
                });
            }
        }

        if (recentSnapshots is not null)
        {
            entries.AddRange(recentSnapshots
                .Where(item => string.Equals(item.Category, "RobotControl", StringComparison.OrdinalIgnoreCase))
                .Take(20)
                .Select(item => new AdminRobotUnifiedEventEntryDto
                {
                    OccurredAtUtc = item.CreatedAtUtc,
                    Stage = "快照阶段",
                    Category = "运行快照",
                    Source = item.Action,
                    Target = item.Target,
                    Severity = "信息",
                    Summary = "已记录假人运行控制快照。",
                    Detail = "快照编号: " + item.SnapshotId + " | 执行人: " + item.Actor
                }));
        }

        if (recentAuditLogs is not null)
        {
            entries.AddRange(recentAuditLogs
                .Where(item => item.Target.StartsWith("GameSvr:Robots:", StringComparison.OrdinalIgnoreCase))
                .Take(30)
                .Select(item => new AdminRobotUnifiedEventEntryDto
                {
                    OccurredAtUtc = item.OccurredAtUtc,
                    Stage = item.Target.Contains("Kick", StringComparison.OrdinalIgnoreCase) ? "回收阶段" : "控制阶段",
                    Category = item.Target.Contains("Kick", StringComparison.OrdinalIgnoreCase) ? "控制/回收" : "控制日志",
                    Source = item.Action,
                    Target = item.Target,
                    Severity = string.IsNullOrWhiteSpace(item.Exception) ? "信息" : "警告",
                    Summary = string.IsNullOrWhiteSpace(item.Exception)
                        ? "已记录后台控制动作。"
                        : "控制动作包含告警或失败原因。",
                    Detail = BuildAuditDetail(item)
                }));
        }

        if (latestSaveError is not null && !string.IsNullOrWhiteSpace(latestSaveError.Detail))
        {
            entries.Add(new AdminRobotUnifiedEventEntryDto
            {
                OccurredAtUtc = latestSaveError.OccurredAtUtc,
                Stage = "保存阶段",
                Category = "保存告警",
                Source = latestSaveError.Source,
                Target = string.IsNullOrWhiteSpace(latestSaveError.Target) ? "当前编辑会话" : latestSaveError.Target,
                Severity = "错误",
                Summary = string.IsNullOrWhiteSpace(latestSaveError.Summary) ? "最近一次 robots 配置页保存失败。" : latestSaveError.Summary,
                Detail = latestSaveError.Detail.Trim()
            });
        }

        var normalizedEntries = entries
            .Select(item => new
            {
                Entry = item,
                Key = string.Join("|",
                    item.Stage.Trim(),
                    item.Category.Trim(),
                    item.Source.Trim(),
                    item.Target.Trim(),
                    item.Severity.Trim(),
                    item.Summary.Trim(),
                    item.Detail.Trim())
            })
            .GroupBy(item => item.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(item => item.Entry.OccurredAtUtc)
                .First()
                .Entry)
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(40)
            .ToArray();

        var categories = normalizedEntries
            .Select(item => item.Category)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var sources = normalizedEntries
            .Select(item => item.Source)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var targets = normalizedEntries
            .Select(item => item.Target)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var actorSummaries = normalizedEntries
            .Where(item => !string.IsNullOrWhiteSpace(item.Source))
            .GroupBy(item => item.Source, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var latest = group
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .First();
                return new AdminRobotUnifiedEventActorSummaryDto
                {
                    Source = group.Key,
                    EventCount = group.Count(),
                    WarningCount = group.Count(item => string.Equals(item.Severity, "警告", StringComparison.OrdinalIgnoreCase)),
                    ErrorCount = group.Count(item => string.Equals(item.Severity, "错误", StringComparison.OrdinalIgnoreCase)),
                    RecentCategory = latest.Category,
                    RecentTarget = latest.Target,
                    RecentSummary = latest.Summary,
                    LastOccurredAtUtc = latest.OccurredAtUtc
                };
            })
            .OrderByDescending(item => item.ErrorCount)
            .ThenByDescending(item => item.WarningCount)
            .ThenByDescending(item => item.EventCount)
            .ThenByDescending(item => item.LastOccurredAtUtc)
            .Take(20)
            .ToArray();

        var targetSummaries = normalizedEntries
            .Where(item => !string.IsNullOrWhiteSpace(item.Target))
            .GroupBy(item => item.Target, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var latest = group
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .First();
                return new AdminRobotUnifiedEventTargetSummaryDto
                {
                    Target = group.Key,
                    EventCount = group.Count(),
                    WarningCount = group.Count(item => string.Equals(item.Severity, "警告", StringComparison.OrdinalIgnoreCase)),
                    ErrorCount = group.Count(item => string.Equals(item.Severity, "错误", StringComparison.OrdinalIgnoreCase)),
                    DistinctSourceCount = group
                        .Select(item => item.Source)
                        .Where(item => !string.IsNullOrWhiteSpace(item))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Count(),
                    RecentCategory = latest.Category,
                    RecentSource = latest.Source,
                    RecentSummary = latest.Summary,
                    LastOccurredAtUtc = latest.OccurredAtUtc
                };
            })
            .OrderByDescending(item => item.ErrorCount)
            .ThenByDescending(item => item.WarningCount)
            .ThenByDescending(item => item.EventCount)
            .ThenByDescending(item => item.LastOccurredAtUtc)
            .Take(20)
            .ToArray();

        var stageSummaries = normalizedEntries
            .Where(item => !string.IsNullOrWhiteSpace(item.Stage))
            .GroupBy(item => item.Stage, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var latest = group
                    .OrderByDescending(item => item.OccurredAtUtc)
                    .First();
                return new AdminRobotUnifiedEventStageSummaryDto
                {
                    Stage = group.Key,
                    EventCount = group.Count(),
                    WarningCount = group.Count(item => string.Equals(item.Severity, "警告", StringComparison.OrdinalIgnoreCase)),
                    ErrorCount = group.Count(item => string.Equals(item.Severity, "错误", StringComparison.OrdinalIgnoreCase)),
                    DistinctSourceCount = group
                        .Select(item => item.Source)
                        .Where(item => !string.IsNullOrWhiteSpace(item))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Count(),
                    DistinctTargetCount = group
                        .Select(item => item.Target)
                        .Where(item => !string.IsNullOrWhiteSpace(item))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Count(),
                    RecentCategory = latest.Category,
                    RecentSource = latest.Source,
                    RecentTarget = latest.Target,
                    LastOccurredAtUtc = latest.OccurredAtUtc
                };
            })
            .OrderByDescending(item => item.ErrorCount)
            .ThenByDescending(item => item.WarningCount)
            .ThenByDescending(item => item.EventCount)
            .ThenByDescending(item => item.LastOccurredAtUtc)
            .ToArray();

        var diagnostics = new List<string>
        {
            "当前统一事件流会把运行控制快照、后台控制日志、复活恢复线索和保存失败告警合并到同一时间序列里，便于先形成跨来源排查视图。",
            "本轮已增加类别、来源和目标维度，供页面侧继续做筛选和聚合；同时会对完全相同的事件做去重，减少重复噪音。",
            "当前已补上按来源角色的聚合摘要，便于先锁定告警最多、恢复最频繁或控制动作最密集的角色，再回看具体事件流水。",
            "当前也已补上按目标/地图/动作的聚合摘要，便于先看异常集中在哪张地图、哪个控制目标或哪个恢复对象上。",
            "当前再补上按阶段的聚合摘要，可先区分问题主要集中在恢复、控制、快照、回收还是保存阶段。",
            "它仍不是完整事件总线：部分时间戳来自运行态快照，部分来自结果区或页面保存失败，因此精度和来源语义还没有完全统一。"
        };

        if (normalizedEntries.Length == 0)
        {
            diagnostics.Add("当前未发现可合并到统一事件流的 robots 事件。");
        }

        return new AdminRobotUnifiedEventPanelDto
        {
            TotalCount = normalizedEntries.Length,
            DistinctCategoryCount = categories.Length,
            DistinctSourceCount = sources.Length,
            DistinctTargetCount = targets.Length,
            Categories = categories,
            Sources = sources,
            Targets = targets,
            Diagnostics = diagnostics,
            ActorSummaries = actorSummaries,
            TargetSummaries = targetSummaries,
            StageSummaries = stageSummaries,
            Entries = normalizedEntries
        };
    }
    private AdminRobotStartPointDto[] ReadStartPoints(IList<string> warnings)
    {
        var candidates = new[]
        {
            Path.Combine(options.BuildRoot, "Mir200", "Envir", "StartPoint.txt")
        };
        var file = candidates.FirstOrDefault(File.Exists);
        if (file is null)
        {
            warnings.Add("StartPoint.txt 当前未发现，出生点摘要不可用。");
            return Array.Empty<AdminRobotStartPointDto>();
        }

        var rows = new List<AdminRobotStartPointDto>();
        var lines = DecodeText(File.ReadAllBytes(file)).Text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = SplitByWhitespace(line, 8);
            if (parts.Length < 3)
            {
                warnings.Add("StartPoint.txt 第 " + (i + 1) + " 行字段不足，已忽略。");
                continue;
            }

            rows.Add(new AdminRobotStartPointDto
            {
                MapName = parts[0].Trim(),
                X = TryParseInt(parts.ElementAtOrDefault(1) ?? "0", 0),
                Y = TryParseInt(parts.ElementAtOrDefault(2) ?? "0", 0),
                NotAllowSay = TryParseInt(parts.ElementAtOrDefault(3) ?? "0", 0) != 0,
                Range = TryParseInt(parts.ElementAtOrDefault(4) ?? "0", 0),
                Type = TryParseInt(parts.ElementAtOrDefault(5) ?? "0", 0)
            });
        }

        return rows.ToArray();
    }

    private AdminRobotMapStrategyDto[] ReadMapStrategies(IList<string> warnings)
    {
        var rows = new List<AdminRobotMapStrategyDto>();
        foreach (var relativePath in RobotMapStrategyScriptPaths)
        {
            var fullPath = ResolveManagedPath(relativePath);
            if (!File.Exists(fullPath))
            {
                warnings.Add(Path.GetFileName(relativePath) + " 当前未发现，地图策略摘要可能不完整。");
                continue;
            }

            var text = DecodeText(File.ReadAllBytes(fullPath)).Text;
            if (fullPath.EndsWith("OfflineRobotSupport.cs", StringComparison.OrdinalIgnoreCase))
            {
                rows.AddRange(ParseOfflineRobotSupportMaps(text));
            }
            else if (fullPath.EndsWith("OfflineRobotSettingsPages.cs", StringComparison.OrdinalIgnoreCase))
            {
                rows.AddRange(ParseOfflineRobotSettingsMaps(text));
            }
        }

        return rows
            .GroupBy(item => item.Category + "|" + item.MapName + "|" + item.Coordinates, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }

    private AdminRobotGlobalSettingDto[] ReadRobotGlobalSettings(IList<string> warnings, IReadOnlyList<string> mapCandidates)
    {
        var fullPath = ResolveManagedPath(Path.Combine("Mir200", "Envir", "CSharpScripts", "SystemScripts", "00Default", "OfflineRobotSupport.cs"));
        if (!File.Exists(fullPath))
        {
            warnings.Add("OfflineRobotSupport.cs 当前未发现，假人全局变量摘要不可用。");
            return Array.Empty<AdminRobotGlobalSettingDto>();
        }

        var text = DecodeText(File.ReadAllBytes(fullPath)).Text;
        var matches = Regex.Matches(text, "\\(\"(?<key>[^\"]+)\",\\s*\"(?<value>[^\"]*)\"\\)");
        var rows = new List<AdminRobotGlobalSettingDto>();
        foreach (Match match in matches)
        {
            var key = match.Groups["key"].Value;
            rows.Add(new AdminRobotGlobalSettingDto
            {
                Key = key,
                DefaultValue = match.Groups["value"].Value,
                Category = GetGlobalSettingCategory(key),
                Description = GetGlobalSettingDescription(key),
                Source = "OfflineRobotSupport.DefaultGlobals",
                IsMapSetting = IsMapSetting(key),
                MapCandidates = IsMapSetting(key) ? mapCandidates : Array.Empty<string>(),
                InputKind = GetGlobalSettingInputKind(key)
            });
        }

        return rows.ToArray();
    }

    private string[] ReadMapCandidates(IList<string> warnings)
    {
        var candidates = new[]
        {
            Path.Combine(options.BuildRoot, "Mir200", "Envir", "MapInfo.txt")
        };
        var file = candidates.FirstOrDefault(File.Exists);
        if (file is null)
        {
            warnings.Add("MapInfo.txt 当前未发现，地图候选列表不可用。");
            return Array.Empty<string>();
        }

        var maps = new List<string>();
        var lines = DecodeText(File.ReadAllBytes(file)).Text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        foreach (var raw in lines)
        {
            var line = (raw ?? string.Empty).Trim();
            if (line.Length == 0 || !line.StartsWith("[", StringComparison.Ordinal))
            {
                continue;
            }

            var end = line.IndexOf(']');
            if (end <= 1)
            {
                continue;
            }

            var content = line[1..end].Trim();
            if (content.Length == 0)
            {
                continue;
            }

            var mapName = SplitByWhitespace(content, 2).ElementAtOrDefault(0)?.Trim();
            if (!string.IsNullOrWhiteSpace(mapName))
            {
                maps.Add(mapName);
            }
        }

        return maps
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IReadOnlyList<AdminRobotMapStrategyDto> ParseOfflineRobotSupportMaps(string text)
    {
        var results = new List<AdminRobotMapStrategyDto>();
        var homeMatches = Regex.Matches(text, @"\{\s*(?<x>\d+)\s*,\s*(?<y>\d+)\s*\}");
        foreach (Match match in homeMatches)
        {
            results.Add(new AdminRobotMapStrategyDto
            {
                Category = "回家点",
                MapName = "3",
                DisplayName = "土城挂机点",
                Coordinates = match.Groups["x"].Value + "," + match.Groups["y"].Value,
                Source = "OfflineRobotSupport.MoveHome"
            });
        }

        var mapMatches = Regex.Matches(text, "Teleport\\(player,\\s*\"(?<map>[^\"]+)\"");
        foreach (Match match in mapMatches)
        {
            var mapName = match.Groups["map"].Value;
            if (mapName == "3")
            {
                continue;
            }

            results.Add(new AdminRobotMapStrategyDto
            {
                Category = "随机外出",
                MapName = mapName,
                DisplayName = mapName,
                Coordinates = "0,0",
                Source = "OfflineRobotSupport.MoveRandomMap"
            });
        }

        return results;
    }

    private static IReadOnlyList<AdminRobotMapStrategyDto> ParseOfflineRobotSettingsMaps(string text)
    {
        var results = new List<AdminRobotMapStrategyDto>();
        var matches = Regex.Matches(text, "SaveGlobalValue\\(RobotGlobalVars,\\s*\"新手地图\",\\s*(?<expr>[^\\)]+)\\)");
        foreach (Match match in matches)
        {
            results.Add(new AdminRobotMapStrategyDto
            {
                Category = "新手地图变量",
                MapName = match.Groups["expr"].Value.Trim(),
                DisplayName = "脚本设置项",
                Coordinates = "-",
                Source = "OfflineRobotSettingsPages"
            });
        }

        return results;
    }

    private static string GetGlobalSettingCategory(string key)
    {
        return key switch
        {
            "新手地图" or "新手等级" or "假人回家" or "假人外出" or "土城挂机数" => "地图与分组",
            "假人挂机时长" or "回起始时间" or "充起始时间" => "运行节奏",
            "假人回城血" or "假人随机血" or "主号回血数" or "英雄回血数" => "战斗阈值",
            "是否加入行会" or "是否允许泡点" or "开一键加载" => "行为开关",
            _ => "通用策略"
        };
    }

    private static string GetGlobalSettingDescription(string key)
    {
        return key switch
        {
            "新手地图" => "定时循环里把假人统一传送到指定地图编号。",
            "新手等级" => "配合新手地图使用的单次传送触发开关。",
            "假人回家" => "触发后把假人统一送回挂机主地图。",
            "假人外出" => "触发后让假人按随机外出脚本分流到战斗地图。",
            "土城挂机数" => "土城区域保留的挂机假人数阈值。",
            "假人挂机时长" => "离线挂机持续时长，单位分钟。",
            "回起始时间" => "随机回收广播间隔，单位毫秒。",
            "充起始时间" => "随机充值广播间隔，单位毫秒。",
            "假人回城血" => "低于该值时回家并补满血蓝。",
            "假人随机血" => "低于该值时随机传送。",
            "主号回血数" => "主号每秒回复 HP/MP 数值。",
            "英雄回血数" => "英雄每秒回复 HP/MP 数值。",
            "是否加入行会" => "控制是否自动加入行会。",
            "是否允许泡点" => "控制是否启用每秒泡点经验。",
            "开一键加载" => "控制部分一键初始化行为。",
            _ => "脚本默认全局变量。"
        };
    }

    private static bool IsMapSetting(string key)
    {
        return key is "新手地图";
    }

    private static string GetGlobalSettingInputKind(string key)
    {
        return key switch
        {
            "新手地图" => "map-select",
            "假人回家" or "假人外出" or "开一键加载" or "踢出所有假人" => "bool-select",
            "新手等级" or "土城挂机数" or "假人挂机时长" or "英雄回血数" or "主号回血数"
                or "假人随机血" or "假人回城血" or "每秒经验数" or "回起始时间" or "充起始时间"
                or "是否加入行会" or "是否允许泡点" or "是否已充值" => "number",
            _ => "text"
        };
    }

    private static AdminRobotMapGroupingSummaryDto BuildMapGroupingSummary(
        IReadOnlyList<AdminRobotGlobalSettingDto> globalSettings,
        IReadOnlyList<AdminRobotMapStrategyDto> mapStrategies)
    {
        var assignedMap = globalSettings.FirstOrDefault(item => item.Key == "新手地图");
        var homeToggle = globalSettings.FirstOrDefault(item => item.Key == "假人回家");
        var outToggle = globalSettings.FirstOrDefault(item => item.Key == "假人外出");
        var hangoutCount = globalSettings.FirstOrDefault(item => item.Key == "土城挂机数");
        var homeMaps = mapStrategies
            .Where(item => item.Category == "回家点")
            .Select(item => item.MapName + "(" + item.Coordinates + ")")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var outMaps = mapStrategies
            .Where(item => item.Category == "随机外出")
            .Select(item => item.MapName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new AdminRobotMapGroupingSummaryDto
        {
            AssignedMapKey = assignedMap?.Key ?? "新手地图",
            AssignedMapDefaultValue = assignedMap?.DefaultValue ?? string.Empty,
            HasHomeToggle = homeToggle is not null,
            HasOutToggle = outToggle is not null,
            HomeToggleDefaultValue = homeToggle?.DefaultValue ?? string.Empty,
            OutToggleDefaultValue = outToggle?.DefaultValue ?? string.Empty,
            HangoutCountDefaultValue = hangoutCount?.DefaultValue ?? string.Empty,
            HomeMaps = homeMaps,
            OutMaps = outMaps
        };
    }

    private static AdminRobotMapPoolSummaryDto BuildMapPoolSummary(
        IReadOnlyList<AdminRobotStartPointDto> startPoints,
        IReadOnlyList<AdminRobotMapStrategyDto> mapStrategies,
        IReadOnlyList<AdminRobotGlobalSettingDto> globalSettings,
        IReadOnlyList<string> mapCandidates)
    {
        var startPointMaps = startPoints
            .Select(item => item.MapName)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var homeMaps = mapStrategies
            .Where(item => item.Category == "回家点")
            .Select(item => item.MapName)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var outMaps = mapStrategies
            .Where(item => item.Category == "随机外出")
            .Select(item => item.MapName)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var assignedMaps = globalSettings
            .Where(item => item.IsMapSetting && !string.IsNullOrWhiteSpace(item.DefaultValue))
            .Select(item => item.DefaultValue)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var coveredMaps = startPointMaps
            .Concat(homeMaps)
            .Concat(outMaps)
            .Concat(assignedMaps)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var uncoveredCandidateMaps = mapCandidates
            .Where(item => !coveredMaps.Contains(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var coverageEntries = mapCandidates
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .Select(item => new AdminRobotMapCoverageEntryDto
            {
                MapName = item,
                InStartPoints = startPointMaps.Contains(item, StringComparer.OrdinalIgnoreCase),
                InHomeMaps = homeMaps.Contains(item, StringComparer.OrdinalIgnoreCase),
                InOutMaps = outMaps.Contains(item, StringComparer.OrdinalIgnoreCase),
                InAssignedMaps = assignedMaps.Contains(item, StringComparer.OrdinalIgnoreCase),
                IsUncovered = !coveredMaps.Contains(item)
            })
            .ToArray();

        return new AdminRobotMapPoolSummaryDto
        {
            CandidateMaps = mapCandidates
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            StartPointMaps = startPointMaps,
            HomeMaps = homeMaps,
            OutMaps = outMaps,
            AssignedMaps = assignedMaps,
            UncoveredCandidateMaps = uncoveredCandidateMaps,
            CoverageEntries = coverageEntries
        };
    }

    private static AdminRobotMapLinkageSummaryDto BuildMapLinkageSummary(IReadOnlyList<AdminRobotGlobalSettingDto> globalSettings)
    {
        var hasSpecifiedMapSetting = globalSettings.Any(item => item.Key == "新手地图");
        var hasHomeToggleSetting = globalSettings.Any(item => item.Key == "假人回家");
        var hasOutToggleSetting = globalSettings.Any(item => item.Key == "假人外出");

        var diagnostics = new List<string>();
        if (hasSpecifiedMapSetting)
        {
            diagnostics.Add("已发现全局变量“新手地图”，NPC 设置页与定时器可共同消费该配置。");
        }
        else
        {
            diagnostics.Add("未发现全局变量“新手地图”，指定地图链路不完整。");
        }

        if (hasHomeToggleSetting)
        {
            diagnostics.Add("已发现全局变量“假人回家”，定时器可按开关触发回家逻辑。");
        }
        else
        {
            diagnostics.Add("未发现全局变量“假人回家”，回家链路不完整。");
        }

        if (hasOutToggleSetting)
        {
            diagnostics.Add("已发现全局变量“假人外出”，定时器可按开关触发随机外出逻辑。");
        }
        else
        {
            diagnostics.Add("未发现全局变量“假人外出”，随机外出链路不完整。");
        }

        return new AdminRobotMapLinkageSummaryDto
        {
            HasSpecifiedMapSetting = hasSpecifiedMapSetting,
            HasTimerMapDispatch = true,
            HasHomeToggleSetting = hasHomeToggleSetting,
            HasHomeTimerDispatch = true,
            HasOutToggleSetting = hasOutToggleSetting,
            HasOutTimerDispatch = true,
            HasNpcSpecifiedMapEntry = true,
            HasNpcHomeEntry = true,
            HasNpcOutEntry = true,
            Diagnostics = diagnostics
        };
    }

    private AdminRobotAutoLoginMapHealthDto BuildAutoLoginMapHealth(
        int accountPoolCount,
        IReadOnlyList<AdminRobotStartPointDto> startPoints,
        IList<string> warnings)
    {
        var entries = new List<AdminRobotStartPointHealthDto>();
        var validMapCount = 0;
        var missingMapCount = 0;
        var outOfBoundsCount = 0;

        foreach (var item in startPoints)
        {
            var mapSize = TryReadMapSize(item.MapName);
            var mapExists = mapSize is not null;
            var coordinatesInBounds = mapExists
                && item.X >= 0
                && item.Y >= 0
                && item.X < mapSize!.Value.Width
                && item.Y < mapSize.Value.Height;
            if (mapExists)
            {
                validMapCount++;
            }
            else
            {
                missingMapCount++;
            }

            if (mapExists && !coordinatesInBounds)
            {
                outOfBoundsCount++;
            }

            entries.Add(new AdminRobotStartPointHealthDto
            {
                MapName = item.MapName,
                X = item.X,
                Y = item.Y,
                Range = item.Range,
                MapExists = mapExists,
                CoordinatesInBounds = coordinatesInBounds,
                Status = !mapExists
                    ? "地图缺失"
                    : coordinatesInBounds
                        ? "可用于出生"
                        : "坐标越界"
            });
        }

        var diagnostics = new List<string>
        {
            "AutoLogin 账号池共 " + accountPoolCount + " 个角色，当前出生点共 " + startPoints.Count + " 条。",
            "其中可定位到运行中地图的出生点 " + validMapCount + " 条，缺失地图 " + missingMapCount + " 条，坐标越界 " + outOfBoundsCount + " 条。"
        };

        if (startPoints.Count == 0)
        {
            diagnostics.Add("当前没有可用出生点，AutoLogin 假人会因为缺少出生地图而被跳过。");
        }
        else if (missingMapCount > 0 || outOfBoundsCount > 0)
        {
            diagnostics.Add("存在出生点地图缺失或坐标越界风险，AutoLogin 假人可能在排队阶段被跳过。");
        }

        return new AdminRobotAutoLoginMapHealthDto
        {
            AccountCount = accountPoolCount,
            StartPointCount = startPoints.Count,
            ValidStartPointMapCount = validMapCount,
            MissingStartPointMapCount = missingMapCount,
            OutOfBoundsStartPointCount = outOfBoundsCount,
            Diagnostics = diagnostics,
            StartPointHealthEntries = entries
        };
    }

    private static AdminRobotBindingHealthDto BuildBindingHealth(
        IReadOnlyList<AdminRobotAccountPoolEntryDto> accountPool,
        IReadOnlyList<AdminRobotScriptBindingDto> scriptBindings,
        IReadOnlyList<AdminRobotModuleFileDto> robotIniFiles)
    {
        var templateNames = robotIniFiles
            .Where(item => item.Exists)
            .Select(item => item.DisplayName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var bindingMap = scriptBindings
            .GroupBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var entries = new List<AdminRobotBindingHealthEntryDto>();
        var boundCount = 0;
        var unboundCount = 0;
        var missingTemplateCount = 0;

        foreach (var account in accountPool)
        {
            var hasBinding = bindingMap.TryGetValue(account.CharacterName, out var binding);
            var rawScriptFile = binding?.ScriptFile ?? string.Empty;
            var normalizedFileName = Path.GetFileName(rawScriptFile.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar));
            var hasResolvedTemplate = hasBinding
                && !string.IsNullOrWhiteSpace(normalizedFileName)
                && templateNames.Contains(normalizedFileName);
            if (hasBinding)
            {
                boundCount++;
            }
            else
            {
                unboundCount++;
            }

            if (hasBinding && !hasResolvedTemplate)
            {
                missingTemplateCount++;
            }

            entries.Add(new AdminRobotBindingHealthEntryDto
            {
                CharacterName = account.CharacterName,
                DisplayName = account.DisplayName,
                ScriptFile = rawScriptFile,
                HasScriptBinding = hasBinding,
                InAutoLoginPool = true,
                HasResolvedRobotTemplate = hasResolvedTemplate,
                Status = !hasBinding
                    ? "缺少脚本绑定"
                    : hasResolvedTemplate
                        ? "可定位模板"
                        : "模板未落地"
            });
        }

        var diagnostics = new List<string>
        {
            "账号池共 " + accountPool.Count + " 个角色，脚本绑定共 " + scriptBindings.Count + " 条。",
            "其中已绑定脚本 " + boundCount + " 个，缺少脚本绑定 " + unboundCount + " 个，绑定但模板未落地 " + missingTemplateCount + " 个。"
        };

        if (unboundCount > 0)
        {
            diagnostics.Add("缺少脚本绑定的角色即使进入 AutoLogin 账号池，也无法形成完整的假人行为配置来源。");
        }

        if (missingTemplateCount > 0)
        {
            diagnostics.Add("部分脚本绑定引用的 RobotIni 模板当前未在项目 RobotIni 目录落地，运行时可能回退到默认属性。");
        }

        return new AdminRobotBindingHealthDto
        {
            AccountPoolCount = accountPool.Count,
            ScriptBindingCount = scriptBindings.Count,
            BoundAccountCount = boundCount,
            UnboundAccountCount = unboundCount,
            MissingTemplateBindingCount = missingTemplateCount,
            Diagnostics = diagnostics,
            Entries = entries
        };
    }

    private static AdminRobotBehaviorRuleHealthDto BuildBehaviorRuleHealth(
        IReadOnlyList<AdminRobotAccountPoolEntryDto> accountPool,
        IReadOnlyList<AdminRobotStrategyTemplateDto> strategyTemplates,
        IReadOnlyList<AdminRobotAutoWearRuleDto> autoWearRules,
        IReadOnlyList<AdminRobotNoAttackRuleDto> noAttackRules)
    {
        var accountNames = accountPool
            .Select(item => item.CharacterName)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var knownJobs = strategyTemplates
            .Select(item => item.Job)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var noAttackEntries = noAttackRules
            .Select(item => new AdminRobotNoAttackRuleHealthEntryDto
            {
                TargetName = item.TargetName,
                Enabled = item.Enabled,
                MatchesAccountPool = accountNames.Contains(item.TargetName),
                Status = !item.Enabled
                    ? "未启用"
                    : accountNames.Contains(item.TargetName)
                        ? "命中账号池角色"
                        : "未命中账号池角色"
            })
            .ToArray();
        var autoWearEntries = autoWearRules
            .Select(item => new AdminRobotAutoWearRuleHealthEntryDto
            {
                Job = item.Job,
                ItemName = item.ItemName,
                Weight = item.Weight,
                CoversKnownJob = CoversKnownJob(item.Job, knownJobs),
                Status = CoversKnownJob(item.Job, knownJobs)
                    ? "命中现有职业模板"
                    : "未命中现有职业模板"
            })
            .ToArray();

        var diagnostics = new List<string>
        {
            "不主动攻击规则共 " + noAttackRules.Count + " 条，其中命中账号池角色 " + noAttackEntries.Count(item => item.MatchesAccountPool && item.Enabled) + " 条。",
            "自动穿戴规则共 " + autoWearRules.Count + " 条，其中命中当前 RobotIni 职业模板 " + autoWearEntries.Count(item => item.CoversKnownJob) + " 条。"
        };

        if (noAttackEntries.Any(item => item.Enabled && !item.MatchesAccountPool))
        {
            diagnostics.Add("部分不主动攻击规则当前未命中账号池角色，它们更可能作用于地图中的其他对象或未来补充的假人角色。");
        }

        if (autoWearEntries.Any(item => !item.CoversKnownJob))
        {
            diagnostics.Add("部分自动穿戴规则当前未命中已知 RobotIni 职业模板，需确认职业值是否仍会被运行中的假人使用。");
        }

        return new AdminRobotBehaviorRuleHealthDto
        {
            NoAttackRuleCount = noAttackRules.Count,
            NoAttackMatchedAccountCount = noAttackEntries.Count(item => item.MatchesAccountPool && item.Enabled),
            AutoWearRuleCount = autoWearRules.Count,
            AutoWearCoveredJobCount = autoWearEntries.Count(item => item.CoversKnownJob),
            Diagnostics = diagnostics,
            NoAttackEntries = noAttackEntries,
            AutoWearEntries = autoWearEntries
        };
    }

    private static bool CoversKnownJob(string rawJob, ISet<string> knownJobs)
    {
        var normalized = rawJob switch
        {
            "0" => "战士",
            "1" => "法师",
            "2" => "道士",
            _ => rawJob
        };
        return knownJobs.Contains(normalized);
    }

    private static AdminRobotRiskOverviewDto BuildRiskOverview(
        AdminRobotAutoLoginMapHealthDto autoLoginMapHealth,
        AdminRobotBindingHealthDto bindingHealth,
        AdminRobotBehaviorRuleHealthDto behaviorRuleHealth,
        AdminRobotMapLinkageSummaryDto mapLinkageSummary,
        IReadOnlyList<string> mapCandidates)
    {
        var highRisk = new List<string>();
        var mediumRisk = new List<string>();

        if (autoLoginMapHealth.StartPointCount == 0)
        {
            highRisk.Add("当前没有可用出生点，AutoLogin 假人会因缺少出生地图而无法排队。");
        }
        else
        {
            if (autoLoginMapHealth.MissingStartPointMapCount > 0)
            {
                highRisk.Add("存在 " + autoLoginMapHealth.MissingStartPointMapCount + " 条出生点地图缺失记录，相关假人可能被直接跳过。");
            }

            if (autoLoginMapHealth.OutOfBoundsStartPointCount > 0)
            {
                highRisk.Add("存在 " + autoLoginMapHealth.OutOfBoundsStartPointCount + " 条出生点坐标越界记录，相关假人可能被直接跳过。");
            }
        }

        if (bindingHealth.UnboundAccountCount > 0)
        {
            highRisk.Add("账号池中有 " + bindingHealth.UnboundAccountCount + " 个角色缺少脚本绑定，无法形成完整行为配置来源。");
        }

        if (bindingHealth.MissingTemplateBindingCount > 0)
        {
            mediumRisk.Add("有 " + bindingHealth.MissingTemplateBindingCount + " 个脚本绑定引用的 RobotIni 模板未落地，运行时可能回退默认属性。");
        }

        if (!mapLinkageSummary.HasSpecifiedMapSetting || !mapLinkageSummary.HasNpcSpecifiedMapEntry || !mapLinkageSummary.HasTimerMapDispatch)
        {
            mediumRisk.Add("指定地图链路未完全闭合，后台修改后未必能完整传递到 NPC 与定时器执行。");
        }

        if (mapCandidates.Count == 0)
        {
            mediumRisk.Add("当前未读取到地图候选列表，地图范围诊断与下拉约束能力受限。");
        }

        if (behaviorRuleHealth.NoAttackEntries.Any(item => item.Enabled && !item.MatchesAccountPool))
        {
            mediumRisk.Add("部分不主动攻击规则当前未命中账号池角色，需要确认其是否面向其他运行对象。");
        }

        if (behaviorRuleHealth.AutoWearEntries.Any(item => !item.CoversKnownJob))
        {
            mediumRisk.Add("部分自动穿戴规则未命中当前 RobotIni 职业模板，需要确认职业覆盖是否完整。");
        }

        return new AdminRobotRiskOverviewDto
        {
            HighRiskCount = highRisk.Count,
            MediumRiskCount = mediumRisk.Count,
            HighRiskItems = highRisk,
            MediumRiskItems = mediumRisk
        };
    }

    private (short Width, short Height)? TryReadMapSize(string mapName)
    {
        if (string.IsNullOrWhiteSpace(mapName))
        {
            return null;
        }

        var candidates = new[]
        {
            Path.Combine(options.BuildRoot, "Mir200", "Map", mapName + ".map")
        };

        var file = candidates.FirstOrDefault(File.Exists);
        if (file is null)
        {
            return null;
        }

        try
        {
            var bytes = File.ReadAllBytes(file);
            if (bytes.Length < 4)
            {
                return null;
            }

            return (BitConverter.ToInt16(bytes, 0), BitConverter.ToInt16(bytes, 2));
        }
        catch
        {
            return null;
        }
    }

    private string EnsureManagedRobotPath(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            throw new ArgumentException("路径不能为空。", nameof(fullPath));
        }

        var safePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, fullPath);
        if (!IsManagedRobotPath(safePath))
        {
            throw new InvalidOperationException("当前路径不在 robots 配置页受管范围内。");
        }

        return safePath;
    }

    private bool IsManagedRobotPath(string fullPath)
    {
        var normalized = Path.GetFullPath(fullPath);
        var robotIniRoots = new[]
        {
            Path.GetFullPath(Path.Combine(options.BuildRoot, "Mir200", "RobotIni")),
            Path.GetFullPath(Path.Combine(options.BuildRoot, "Mir200", "Envir", "RobotIni"))
        };
        if (robotIniRoots.Any(root => normalized.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        var managedRoots = ManagedConfigRelativePaths
            .Select(ResolveManagedPath)
            .ToArray();
        if (managedRoots.Any(path => string.Equals(path, normalized, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return ScriptRelativePaths
            .Select(ResolveManagedPath)
            .Any(path => string.Equals(path, normalized, StringComparison.OrdinalIgnoreCase));
    }

    private string ResolveManagedPath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            return Path.GetFullPath(relativePath);
        }

        return Path.GetFullPath(Path.Combine(options.BuildRoot, relativePath));
    }

    private static bool IsEditableRobotTextFile(string fullPath)
    {
        return !fullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildSaveDetail(string path, AdminBackupRecordDto? backup)
    {
        return "Path=" + path + (backup is null ? string.Empty : "; Backup=" + backup.BackupPath);
    }

    private static string BuildTextSnapshot(string text)
    {
        var normalized = text ?? string.Empty;
        var bytes = Encoding.UTF8.GetBytes(normalized);
        var sha = SHA256.HashData(bytes);
        return JsonSerializer.Serialize(new
        {
            LineCount = normalized.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Length,
            Length = normalized.Length,
            Sha256 = Convert.ToHexString(sha).ToLowerInvariant()
        });
    }

    private static string BuildDiffSummary(string oldText, string newText)
    {
        var oldLines = (oldText ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var newLines = (newText ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var changed = 0;
        var max = Math.Max(oldLines.Length, newLines.Length);
        var firstDifferences = new List<int>();
        for (var i = 0; i < max; i++)
        {
            var oldLine = i < oldLines.Length ? oldLines[i] : string.Empty;
            var newLine = i < newLines.Length ? newLines[i] : string.Empty;
            if (!string.Equals(oldLine, newLine, StringComparison.Ordinal))
            {
                changed++;
                if (firstDifferences.Count < 10)
                {
                    firstDifferences.Add(i + 1);
                }
            }
        }

        return "ChangedLines=" + changed
            + "; OldLines=" + oldLines.Length
            + "; NewLines=" + newLines.Length
            + "; FirstDiffLines=" + string.Join(",", firstDifferences);
    }

    private static (string Text, string EncodingName) DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (Encoding.UTF8.GetString(bytes), "UTF-8 BOM");
        }

        try
        {
            var utf8Strict = new UTF8Encoding(false, true);
            return (utf8Strict.GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            var gb18030 = SystemModule.LegacyProtocolEncoding.Gb18030;
            return (gb18030.GetString(bytes), "GB18030");
        }
    }

    private static AdminStructuredTableDocumentDto BuildStructuredDocument(AdminTextFileDocumentDto document)
    {
        var fileName = Path.GetFileName(document.FullPath);
        return fileName switch
        {
            "AutoLogin.txt" => ParseAutoLogin(document),
            "Robot.txt" => ParseRobot(document),
            "BotNoAttackList.txt" => ParseBotNoAttack(document),
            "BotAutoWearEquipments.txt" => ParseBotAutoWear(document),
            "假人全局变量.txt" => ParseRobotGlobals(document),
            _ when document.FullPath.Contains(Path.DirectorySeparatorChar + "RobotIni" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || document.FullPath.Contains("/RobotIni/", StringComparison.OrdinalIgnoreCase) => ParseRobotIni(document),
            _ => new AdminStructuredTableDocumentDto
            {
                DisplayName = document.DisplayName,
                Kind = string.Empty,
                Available = false
            }
        };
    }

    private static AdminStructuredTableDocumentDto ParseAutoLogin(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in EnumerateDataLines(document.Content))
        {
            var parts = SplitByWhitespace(line.Text, 2);
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
            {
                warnings.Add("第 " + line.LineNumber + " 行角色名为空，已忽略。");
                continue;
            }

            var name = parts[0].Trim();
            if (!duplicates.Add(name))
            {
                warnings.Add("第 " + line.LineNumber + " 行角色名重复: " + name);
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = line.LineNumber,
                Values =
                [
                    name,
                    parts.Length > 1 ? parts[1].Trim() : string.Empty
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "AutoLogin",
            Available = true,
            Columns = ["角色名", "显示名"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static AdminStructuredTableDocumentDto ParseRobot(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in EnumerateDataLines(document.Content))
        {
            var match = Regex.Match(line.Text, @"^(?<name>[^/\s\t]+)[/\s\t]+(?<script>\S+)$");
            if (!match.Success)
            {
                warnings.Add("第 " + line.LineNumber + " 行格式非法，期望 `角色名 脚本文件`。");
                continue;
            }

            var name = match.Groups["name"].Value.Trim();
            if (!duplicates.Add(name))
            {
                warnings.Add("第 " + line.LineNumber + " 行角色名重复: " + name);
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = line.LineNumber,
                Values =
                [
                    name,
                    match.Groups["script"].Value.Trim()
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "Robot",
            Available = true,
            Columns = ["角色名", "脚本文件"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static AdminStructuredTableDocumentDto ParseBotNoAttack(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        foreach (var line in EnumerateDataLines(document.Content))
        {
            var parts = SplitByWhitespace(line.Text, 3);
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
            {
                warnings.Add("第 " + line.LineNumber + " 行名称为空，已忽略。");
                continue;
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = line.LineNumber,
                Values =
                [
                    parts[0].Trim(),
                    parts.Length > 1 ? parts[1].Trim() : "1"
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "BotNoAttack",
            Available = true,
            Columns = ["名称", "启用值"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static AdminStructuredTableDocumentDto ParseBotAutoWear(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in EnumerateDataLines(document.Content))
        {
            var text = StripInlineComment(line.Text, "//").Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var parts = SplitByWhitespace(text, 3);
            if (parts.Length < 3)
            {
                warnings.Add("第 " + line.LineNumber + " 行字段不足，期望 `职业 物品名 权重`。");
                continue;
            }

            var key = parts[0].Trim() + "|" + parts[1].Trim();
            if (!duplicates.Add(key))
            {
                warnings.Add("第 " + line.LineNumber + " 行职业与物品组合重复: " + key);
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = line.LineNumber,
                Values =
                [
                    DescribeJob(parts[0].Trim()),
                    parts[1].Trim(),
                    parts[2].Trim()
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "BotAutoWear",
            Available = true,
            Columns = ["职业", "物品名", "权重"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static AdminStructuredTableDocumentDto ParseRobotGlobals(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        foreach (var line in EnumerateDataLines(document.Content))
        {
            var parts = SplitByWhitespace(line.Text, 3);
            if (parts.Length < 2)
            {
                warnings.Add("第 " + line.LineNumber + " 行格式非法，期望 `分组 键名 值`。");
                continue;
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = line.LineNumber,
                Values =
                [
                    parts[0].Trim(),
                    parts[1].Trim(),
                    parts.Length > 2 ? parts[2].Trim() : string.Empty
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "RobotGlobals",
            Available = true,
            Columns = ["分组", "键名", "值"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static AdminStructuredTableDocumentDto ParseRobotIni(AdminTextFileDocumentDto document)
    {
        var rows = new List<AdminStructuredTableRowDto>();
        var warnings = new List<string>();
        var lines = (document.Content ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var currentSection = string.Empty;
        var duplicateKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i] ?? string.Empty;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal) && line.Length > 2)
            {
                currentSection = line[1..^1].Trim();
                continue;
            }

            if (!string.Equals(currentSection, "Info", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(currentSection, "UseItems", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var index = line.IndexOf('=');
            if (index <= 0)
            {
                warnings.Add("第 " + (i + 1) + " 行缺少 =，已忽略。");
                continue;
            }

            var key = line[..index].Trim();
            var value = line[(index + 1)..].Trim();
            if (key.Length == 0)
            {
                warnings.Add("第 " + (i + 1) + " 行键名为空，已忽略。");
                continue;
            }

            var duplicateKey = currentSection + "|" + key;
            if (!duplicateKeys.Add(duplicateKey))
            {
                warnings.Add("第 " + (i + 1) + " 行键名重复: " + duplicateKey);
            }

            rows.Add(new AdminStructuredTableRowDto
            {
                LineNumber = i + 1,
                Values =
                [
                    currentSection,
                    key,
                    value
                ]
            });
        }

        return new AdminStructuredTableDocumentDto
        {
            DisplayName = document.DisplayName,
            Kind = "RobotIni",
            Available = true,
            Columns = ["分节", "键名", "值"],
            Rows = rows,
            Warnings = warnings
        };
    }

    private static IReadOnlyList<string> ValidateStructuredText(string fullPath, string text)
    {
        var kind = Path.GetFileName(fullPath) switch
        {
            "AutoLogin.txt" => "AutoLogin",
            "Robot.txt" => "Robot",
            "BotNoAttackList.txt" => "BotNoAttack",
            "BotAutoWearEquipments.txt" => "BotAutoWear",
            "假人全局变量.txt" => "RobotGlobals",
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(kind)
            && (fullPath.Contains(Path.DirectorySeparatorChar + "RobotIni" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || fullPath.Contains("/RobotIni/", StringComparison.OrdinalIgnoreCase)))
        {
            kind = "RobotIni";
        }
        if (string.IsNullOrWhiteSpace(kind))
        {
            return Array.Empty<string>();
        }

        var errors = new List<string>();
        var lines = EnumerateDataLines(text).ToArray();
        var duplicateKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            var parts = SplitByWhitespace(line.Text, 3);
            switch (kind)
            {
                case "AutoLogin":
                    if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                    {
                        errors.Add("第 " + line.LineNumber + " 行角色名不能为空。");
                        break;
                    }
                    if (parts[0].Contains(' ') || parts[0].Contains('\t'))
                    {
                        errors.Add("第 " + line.LineNumber + " 行角色名不能包含空白字符。");
                    }
                    if (!duplicateKeys.Add(parts[0].Trim()))
                    {
                        errors.Add("第 " + line.LineNumber + " 行角色名重复: " + parts[0].Trim());
                    }
                    break;
                case "Robot":
                    var match = Regex.Match(line.Text, @"^(?<name>[^/\s\t]+)[/\s\t]+(?<script>\S+)$");
                    if (!match.Success)
                    {
                        errors.Add("第 " + line.LineNumber + " 行格式非法，期望 `角色名 脚本文件`。");
                        break;
                    }
                    var name = match.Groups["name"].Value.Trim();
                    var script = match.Groups["script"].Value.Trim();
                    if (!duplicateKeys.Add(name))
                    {
                        errors.Add("第 " + line.LineNumber + " 行角色名重复: " + name);
                    }
                    if (string.IsNullOrWhiteSpace(script))
                    {
                        errors.Add("第 " + line.LineNumber + " 行脚本文件不能为空。");
                    }
                    break;
                case "BotNoAttack":
                    if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                    {
                        errors.Add("第 " + line.LineNumber + " 行名称不能为空。");
                        break;
                    }
                    if (parts.Length > 1)
                    {
                        if (!int.TryParse(parts[1], out var enabled) || enabled is < 0 or > 1)
                        {
                            errors.Add("第 " + line.LineNumber + " 行启用值必须是 0 或 1。");
                        }
                    }
                    break;
                case "BotAutoWear":
                    if (parts.Length < 3)
                    {
                        errors.Add("第 " + line.LineNumber + " 行字段不足，期望 `职业 物品名 权重`。");
                        break;
                    }
                    if (!TryParseJob(parts[0], out _))
                    {
                        errors.Add("第 " + line.LineNumber + " 行职业必须是 0/1/2 或 战士/法师/道士。");
                    }
                    if (string.IsNullOrWhiteSpace(parts[1]))
                    {
                        errors.Add("第 " + line.LineNumber + " 行物品名不能为空。");
                    }
                    if (!int.TryParse(parts[2], out var weight) || weight <= 0)
                    {
                        errors.Add("第 " + line.LineNumber + " 行权重必须是正整数。");
                    }
                    var combo = parts[0].Trim() + "|" + parts[1].Trim();
                    if (!duplicateKeys.Add(combo))
                    {
                        errors.Add("第 " + line.LineNumber + " 行职业与物品组合重复: " + combo);
                    }
                    break;
                case "RobotGlobals":
                    if (parts.Length < 2)
                    {
                        errors.Add("第 " + line.LineNumber + " 行至少需要分组和键名。");
                        break;
                    }
                    if (string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                    {
                        errors.Add("第 " + line.LineNumber + " 行分组和键名不能为空。");
                    }
                    break;
                case "RobotIni":
                    var rawText = line.Text;
                    var index = rawText.IndexOf('=');
                    if (index <= 0)
                    {
                        errors.Add("第 " + line.LineNumber + " 行必须是 key=value。");
                        break;
                    }
                    var key = rawText[..index].Trim();
                    if (key.Length == 0)
                    {
                        errors.Add("第 " + line.LineNumber + " 行键名不能为空。");
                    }
                    break;
            }
        }

        return errors;
    }

    private static IEnumerable<StructuredLine> EnumerateDataLines(string text)
    {
        var lines = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = (lines[i] ?? string.Empty).Trim();
            if (trimmed.Length == 0
                || trimmed.StartsWith(";", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal)
                || trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            yield return new StructuredLine(i + 1, trimmed);
        }
    }

    private static string[] SplitByWhitespace(string text, int maxParts)
    {
        return (text ?? string.Empty).Split(
            new[] { ' ', '\t' },
            maxParts,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string StripInlineComment(string text, string marker)
    {
        var source = text ?? string.Empty;
        var index = source.IndexOf(marker, StringComparison.Ordinal);
        return index >= 0 ? source[..index] : source;
    }

    private static string DescribeJob(string value)
    {
        return value switch
        {
            "0" => "战士",
            "1" => "法师",
            "2" => "道士",
            _ => value
        };
    }

    private static bool TryParseJob(string value, out int job)
    {
        job = value switch
        {
            "战士" => 0,
            "法师" => 1,
            "道士" => 2,
            _ => -1
        };
        if (job >= 0)
        {
            return true;
        }

        return int.TryParse(value, out job) && job is >= 0 and <= 2;
    }

    private static Dictionary<string, string> ParseIniSection(string text, string sectionName)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var lines = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var currentSection = string.Empty;
        foreach (var raw in lines)
        {
            var line = (raw ?? string.Empty).Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal) && line.Length > 2)
            {
                currentSection = line[1..^1].Trim();
                continue;
            }

            if (!string.Equals(currentSection, sectionName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var index = line.IndexOf('=');
            if (index <= 0)
            {
                continue;
            }

            var key = line[..index].Trim();
            var value = line[(index + 1)..].Trim();
            if (key.Length > 0)
            {
                result[key] = value;
            }
        }

        return result;
    }

    private static string[] SplitList(string value)
    {
        return (value ?? string.Empty)
            .Split(new[] { '|', '\\', '/', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => item.Length > 0)
            .ToArray();
    }

    private static IReadOnlyList<string> BuildRobotIniDiagnostics(IReadOnlyDictionary<string, string> info)
    {
        var diagnostics = new List<string>();
        if (!info.ContainsKey("UseSkill"))
        {
            diagnostics.Add("未配置 UseSkill。");
        }

        if (!info.ContainsKey("InitItems"))
        {
            diagnostics.Add("未配置 InitItems。");
        }

        if (!info.ContainsKey("ProtectStatus"))
        {
            diagnostics.Add("未显式配置 ProtectStatus，运行时将走默认值。");
        }

        return diagnostics;
    }

    private static int TryParseInt(string value, int defaultValue)
    {
        return int.TryParse(value?.Trim(), out var parsed) ? parsed : defaultValue;
    }

    private static string CleanText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private static bool TryParseBool(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized == "1"
            || string.Equals(normalized, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "yes", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "是", StringComparison.OrdinalIgnoreCase);
    }

    private static string DescribeGender(string value)
    {
        return (value ?? string.Empty).Trim() switch
        {
            "1" => "女",
            "女" => "女",
            "Woman" => "女",
            "WoMan" => "女",
            "Female" => "女",
            _ => "男"
        };
    }

    private static string DescribeAttackMode(int value)
    {
        return value switch
        {
            0 => "和平",
            1 => "夫妻",
            2 => "师徒",
            3 => "编组",
            4 => "行会",
            5 => "善恶",
            6 => "全体",
            _ => value.ToString()
        };
    }

    private static string BuildAutoLoginText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = rows
            .Where(row => row.Count >= 1 && !string.IsNullOrWhiteSpace(row[0]))
            .Select(row =>
            {
                var name = row[0].Trim();
                var display = row.Count > 1 ? row[1].Trim() : string.Empty;
                return string.IsNullOrWhiteSpace(display) ? name : name + " " + display;
            });
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildRobotText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = rows
            .Where(row => row.Count >= 2
                && !string.IsNullOrWhiteSpace(row[0])
                && !string.IsNullOrWhiteSpace(row[1]))
            .Select(row => row[0].Trim() + "\t" + row[1].Trim());
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildBotNoAttackText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = rows
            .Where(row => row.Count >= 1 && !string.IsNullOrWhiteSpace(row[0]))
            .Select(row =>
            {
                var name = row[0].Trim();
                var enabled = row.Count > 1 && !string.IsNullOrWhiteSpace(row[1]) ? row[1].Trim() : "1";
                return name + " " + enabled;
            });
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildBotAutoWearText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = rows
            .Where(row => row.Count >= 3
                && !string.IsNullOrWhiteSpace(row[0])
                && !string.IsNullOrWhiteSpace(row[1])
                && !string.IsNullOrWhiteSpace(row[2]))
            .Select(row => NormalizeJobValue(row[0].Trim()) + " " + row[1].Trim() + " " + row[2].Trim());
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildRobotGlobalsText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var lines = rows
            .Where(row => row.Count >= 2
                && !string.IsNullOrWhiteSpace(row[0])
                && !string.IsNullOrWhiteSpace(row[1]))
            .Select(row =>
            {
                var group = row[0].Trim();
                var key = row[1].Trim();
                var value = row.Count > 2 ? row[2].Trim() : string.Empty;
                return string.IsNullOrWhiteSpace(value)
                    ? group + " " + key
                    : group + " " + key + " " + value;
            });
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildRobotIniText(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var infoRows = rows
            .Where(row => row.Count >= 2
                && string.Equals(row[0].Trim(), "Info", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(row[1]))
            .Select(row => new KeyValuePair<string, string>(row[1].Trim(), row.Count > 2 ? row[2].Trim() : string.Empty))
            .ToList();
        var useItemRows = rows
            .Where(row => row.Count >= 2
                && string.Equals(row[0].Trim(), "UseItems", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(row[1]))
            .Select(row => new KeyValuePair<string, string>(row[1].Trim(), row.Count > 2 ? row[2].Trim() : string.Empty))
            .ToList();

        var sections = new List<string>();
        if (infoRows.Count > 0)
        {
            sections.Add("[Info]");
            sections.AddRange(infoRows.Select(item => item.Key + "=" + item.Value));
        }

        if (useItemRows.Count > 0)
        {
            if (sections.Count > 0)
            {
                sections.Add(string.Empty);
            }

            sections.Add("[UseItems]");
            sections.AddRange(useItemRows.Select(item => item.Key + "=" + item.Value));
        }

        return string.Join(Environment.NewLine, sections);
    }

    private static string NormalizeJobValue(string value)
    {
        return value switch
        {
            "战士" => "0",
            "法师" => "1",
            "道士" => "2",
            _ => value
        };
    }

    private sealed class RobotRuntimeStateDocument
    {
        public int Version { get; set; }

        public DateTime CreatedUtc { get; set; }

        public List<RobotRuntimeStateEntry> Robots { get; set; } = new();
    }

    private sealed class RobotRuntimeStateEntry
    {
        public string Source { get; set; } = string.Empty;

        public string CharacterName { get; set; } = string.Empty;

        public string Account { get; set; } = string.Empty;

        public int SessionId { get; set; }

        public string MapName { get; set; } = string.Empty;

        public int X { get; set; }

        public int Y { get; set; }

        public int Direction { get; set; }

        public string ConfigFileName { get; set; } = string.Empty;

        public string HeroConfigFileName { get; set; } = string.Empty;

        public string FilePath { get; set; } = string.Empty;

        public string ConfigListFileName { get; set; } = string.Empty;

        public string HeroConfigListFileName { get; set; } = string.Empty;

        public bool HasRuntimeState { get; set; }

        public string HomeMap { get; set; } = string.Empty;

        public int HomeX { get; set; }

        public int HomeY { get; set; }

        public bool ProtectStatus { get; set; }

        public string ManagedMapName { get; set; } = string.Empty;

        public int ProtectTargetX { get; set; }

        public int ProtectTargetY { get; set; }

        public bool ProtectOK { get; set; }

        public int GotoProtectXYCount { get; set; }

        public bool AIStarted { get; set; }

        public bool Death { get; set; }

        public bool AutoRevivePending { get; set; }

        public int AutoReviveCount { get; set; }
    }

    private readonly record struct StructuredLine(int LineNumber, string Text);
}
