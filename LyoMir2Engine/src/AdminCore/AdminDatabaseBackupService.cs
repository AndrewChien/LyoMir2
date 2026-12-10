using System.Globalization;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace AdminCore;

public sealed class AdminDatabaseBackupService : IAdminDatabaseBackupService
{
    private const int MaxTableBackupCount = 12;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> MySqlSnapshotConsistentEngines = new(StringComparer.OrdinalIgnoreCase)
    {
        "InnoDB",
        "NDB",
        "NDBCLUSTER",
        "MyRocks"
    };

    private static readonly (string Name, string RelativePath)[] MySqlConfigCandidates =
    {
        ("DBSvr", Path.Combine("DBServer", "dbsvr.conf")),
        ("GameSvr", Path.Combine("Mir200", "Server.conf")),
        ("LoginSvr", Path.Combine("LoginSrv", "Logsrv.conf"))
    };
    private static readonly CharacterBackupTablePlan[] CharacterBackupTables =
    {
        new("TBL_HUMRECORD", "FLD_CharName", true),
        new("TBL_CHARACTER", "Id", false),
        new("TBL_CHARACTER_ABLITY", "FLD_PlayerId", false),
        new("TBL_BONUSABILITY", "FLD_PLAYERID", false),
        new("TBL_CHARACTER_MAGIC", "FLD_PLAYERID", false),
        new("TBL_ITEM", "FLD_PLAYERID", false),
        new("TBL_Storages", "FLD_PLAYERID", false),
        new("TBL_CHARACTER_STATUS", "FLD_PlayerId", false),
        new("TBL_QUEST", "FLD_PLAYERID", false)
    };

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminRuntimeSnapshotService snapshotService;
    private readonly IAdminServiceControlService serviceControlService;

    public AdminDatabaseBackupService(
        AdminProjectOptions options,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink,
        IAdminRuntimeSnapshotService snapshotService,
        IAdminServiceControlService serviceControlService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        this.serviceControlService = serviceControlService ?? throw new ArgumentNullException(nameof(serviceControlService));
    }

    public async ValueTask<AdminDatabaseBackupResultDto> BackupSqliteDatabaseAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        var candidateFiles = new[]
        {
            databasePath,
            databasePath + "-wal",
            databasePath + "-shm"
        };
        var existingFiles = candidateFiles.Where(File.Exists).ToArray();

        var backups = new List<AdminBackupRecordDto>(existingFiles.Length);
        foreach (var path in existingFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            backups.Add(await backupService.BackupFileAsync(path, "sqlite-database-manual", cancellationToken).ConfigureAwait(false));
        }

        var result = new AdminDatabaseBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DatabaseName = "Mir2.db",
            Provider = "SQLite",
            RequestedFileCount = candidateFiles.Length,
            BackedUpFileCount = backups.Count,
            SkippedFileCount = Math.Max(0, candidateFiles.Length - backups.Count),
            Files = backups
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupSqliteBusinessDatabase",
            Target = "Database:SQLite:Mir2.db",
            Result = "Success",
            Detail = $"已备份 SQLite 业务数据库文件 {result.BackedUpFileCount} 个，跳过 {result.SkippedFileCount} 个。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminDatabaseBackupResultDto> BackupMySqlDatabaseAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default)
    {
        var source = ResolveMySqlBackupSource();
        var builder = new MySqlConnectionStringBuilder(source.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException("MySQL 连接串未声明数据库名，无法备份。");
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-mysql-database-manual");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, MakeSafeFileName(builder.Database) + ".sql");

        DatabaseTableDumpStats stats;
        try
        {
            stats = await WriteMySqlDumpAsync(builder.ConnectionString, builder.Database, backupPath, null, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is MySqlException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            TryDeleteFile(backupPath);
            throw new InvalidOperationException("MySQL 数据库备份失败：" + ex.Message, ex);
        }

        var info = new FileInfo(backupPath);
        var record = new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = source.ConfigName + ":" + builder.Database,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };

        var result = new AdminDatabaseBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DatabaseName = builder.Database,
            Provider = "MySQL",
            RequestedFileCount = 1,
            BackedUpFileCount = 1,
            SkippedFileCount = 0,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            Tables = stats.Tables,
            Files = [record]
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupMySqlBusinessDatabase",
            Target = "Database:MySQL:" + builder.Database,
            Result = "Success",
            Detail = $"已备份 MySQL 业务数据库 {builder.Database}，表 {result.TableCount} 张，行 {result.RowCount} 条。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminDatabaseBackupResultDto> BackupDatabaseTablesAsync(
        string actor,
        string? clientIp,
        AdminDatabaseTableBackupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var provider = NormalizeProvider(request.Provider);
        var tables = NormalizeRequestedTables(request.TableNames);
        return provider switch
        {
            "SQLite" => await BackupSqliteTablesAsync(actor, clientIp, tables, cancellationToken).ConfigureAwait(false),
            "MySQL" => await BackupMySqlTablesAsync(actor, clientIp, tables, cancellationToken).ConfigureAwait(false),
            _ => throw new InvalidOperationException("不支持的数据库提供方：" + request.Provider)
        };
    }

    public async ValueTask<AdminDatabaseBackupResultDto> BackupDatabaseByConditionAsync(
        string actor,
        string? clientIp,
        AdminDatabaseConditionalBackupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var provider = NormalizeProvider(request.Provider);
        var condition = NormalizeConditionalBackupRequest(request.ConditionKind, request.Value);
        return provider switch
        {
            "SQLite" => await BackupSqliteCharacterPackageAsync(actor, clientIp, condition, cancellationToken).ConfigureAwait(false),
            "MySQL" => await BackupMySqlCharacterPackageAsync(actor, clientIp, condition, cancellationToken).ConfigureAwait(false),
            _ => throw new InvalidOperationException("不支持的数据库提供方：" + request.Provider)
        };
    }

    public async ValueTask<AdminDatabaseRestoreDrillResultDto> DrillDatabaseRestoreAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreDrillRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var backupPath = AdminPathGuard.RequirePathUnderRoot(options.BackupRoot, request.BackupPath);
        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("数据库备份文件不存在，无法执行恢复演练。", backupPath);
        }

        var info = new FileInfo(backupPath);
        var sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false);
        var provider = InferProviderFromBackupPath(backupPath);
        var stats = IsSqliteDatabaseFile(backupPath)
            ? await DrillSqliteDatabaseFileAsync(backupPath, cancellationToken).ConfigureAwait(false)
            : await DrillSqlDumpFileAsync(backupPath, cancellationToken).ConfigureAwait(false);
        var plan = BuildDatabaseRestorePlan(backupPath, stats);
        var diffPreview = await BuildDatabaseRestoreDiffPreviewAsync(plan, stats, cancellationToken).ConfigureAwait(false);
        var result = new AdminDatabaseRestoreDrillResultDto
        {
            DrilledAtUtc = DateTimeOffset.UtcNow,
            BackupPath = backupPath,
            Provider = plan.Provider.Length == 0 ? provider : plan.Provider,
            BackupKind = stats.BackupKind,
            SizeBytes = info.Length,
            Sha256 = sha256,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            StatementCount = stats.StatementCount,
            IntegrityStatus = stats.IntegrityStatus,
            CanRestore = plan.CanRestore,
            BlockReason = plan.BlockReason,
            Summary = stats.Summary,
            DiffPreview = diffPreview
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.DrilledAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "DrillDatabaseRestore",
            Target = "DatabaseRestoreDrill:" + provider + ":" + Path.GetFileName(backupPath),
            Result = "Success",
            Detail = result.Summary + " " + result.DiffPreview.Summary,
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminDatabaseRestoreResultDto> RestoreDatabaseAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var backupPath = AdminPathGuard.RequirePathUnderRoot(options.BackupRoot, request.BackupPath);
        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("数据库备份文件不存在，无法执行恢复。", backupPath);
        }

        var backupSha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(request.ExpectedBackupSha256)
            && !string.Equals(backupSha256, request.ExpectedBackupSha256.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("数据库备份文件校验值已变化，请重新演练后再恢复。");
        }

        var stats = IsSqliteDatabaseFile(backupPath)
            ? await DrillSqliteDatabaseFileAsync(backupPath, cancellationToken).ConfigureAwait(false)
            : await DrillSqlDumpFileAsync(backupPath, cancellationToken).ConfigureAwait(false);
        var plan = BuildDatabaseRestorePlan(backupPath, stats);
        if (!plan.CanRestore)
        {
            throw new InvalidOperationException(plan.BlockReason ?? "当前数据库备份不允许执行恢复。");
        }

        var serviceStopResult = await StopRunningServicesForDatabaseRestoreAsync(actor, clientIp, request, cancellationToken).ConfigureAwait(false);
        var serviceStopGuard = await RequireNoRunningServicesForDatabaseRestoreAsync(serviceStopResult is not null, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<AdminBackupRecordDto> preRestoreBackups;
        var executedStatements = stats.StatementCount;
        AdminRuntimeSnapshotRecordDto snapshot;
        switch (plan.Target)
        {
            case DatabaseRestoreTarget.SqliteDatabaseFile:
                preRestoreBackups = await BackupCurrentSqliteDatabaseFilesAsync("sqlite-database-restore-presave", cancellationToken).ConfigureAwait(false);
                snapshot = await CreateDatabaseRestoreSnapshotAsync(
                    actor,
                    clientIp,
                    request,
                    backupPath,
                    backupSha256,
                    plan,
                    stats,
                    serviceStopGuard,
                    serviceStopResult,
                    preRestoreBackups,
                    cancellationToken).ConfigureAwait(false);
                await RestoreSqliteDatabaseFileAsync(backupPath, cancellationToken).ConfigureAwait(false);
                break;
            case DatabaseRestoreTarget.SqliteSqlDump:
                preRestoreBackups = await BackupCurrentSqliteDatabaseFilesAsync("sqlite-dump-restore-presave", cancellationToken).ConfigureAwait(false);
                snapshot = await CreateDatabaseRestoreSnapshotAsync(
                    actor,
                    clientIp,
                    request,
                    backupPath,
                    backupSha256,
                    plan,
                    stats,
                    serviceStopGuard,
                    serviceStopResult,
                    preRestoreBackups,
                    cancellationToken).ConfigureAwait(false);
                executedStatements = await RestoreSqliteDumpAsync(backupPath, cancellationToken).ConfigureAwait(false);
                break;
            case DatabaseRestoreTarget.MySqlSqlDump:
                preRestoreBackups = [await BackupCurrentMySqlDatabaseAsync("mysql-dump-restore-presave", cancellationToken).ConfigureAwait(false)];
                snapshot = await CreateDatabaseRestoreSnapshotAsync(
                    actor,
                    clientIp,
                    request,
                    backupPath,
                    backupSha256,
                    plan,
                    stats,
                    serviceStopGuard,
                    serviceStopResult,
                    preRestoreBackups,
                    cancellationToken).ConfigureAwait(false);
                executedStatements = await RestoreMySqlDumpAsync(backupPath, cancellationToken).ConfigureAwait(false);
                break;
            default:
                throw new InvalidOperationException("当前数据库备份不允许执行恢复。");
        }

        var result = new AdminDatabaseRestoreResultDto
        {
            RestoredAtUtc = DateTimeOffset.UtcNow,
            Provider = plan.Provider,
            BackupKind = plan.BackupKind,
            BackupPath = backupPath,
            BackupSha256 = backupSha256,
            PreRestoreBackups = preRestoreBackups,
            ServiceStopResult = serviceStopResult,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            StatementCount = executedStatements,
            Summary = BuildDatabaseRestoreSummary(plan, stats, executedStatements, preRestoreBackups.Count)
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.RestoredAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "RestoreBusinessDatabaseFromBackup",
            Target = "DatabaseRestore:" + plan.Provider + ":" + Path.GetFileName(backupPath),
            Result = "Success",
            Detail = JsonSerializer.Serialize(new
            {
                Summary = result.Summary,
                Request = new
                {
                    request.BackupPath,
                    request.ExpectedBackupSha256,
                    request.ServiceStopCheckSummary,
                    request.RunningServiceCountAtConfirmation,
                    request.ServiceStopCheckedAtUtc,
                    request.StopRunningServicesBeforeRestore,
                    request.DiffPreviewSummary
                },
                ServiceStopResult = serviceStopResult,
                ServiceStopGuard = serviceStopGuard,
                Snapshot = snapshot,
                Result = new
                {
                    result.Summary,
                    Restore = result
                }
            }, JsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(preRestoreBackups, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private ValueTask<AdminRuntimeSnapshotRecordDto> CreateDatabaseRestoreSnapshotAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreApplyRequestDto request,
        string backupPath,
        string backupSha256,
        DatabaseRestorePlan plan,
        DatabaseRestoreDrillStats stats,
        DatabaseRestoreServiceStopGuard serviceStopGuard,
        AdminServiceBulkControlResultDto? serviceStopResult,
        IReadOnlyList<AdminBackupRecordDto> preRestoreBackups,
        CancellationToken cancellationToken)
    {
        return snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "BackupRestore",
            "BusinessDatabaseRestore",
            plan.Provider + ":" + Path.GetFileName(backupPath),
            "RestoreBusinessDatabaseFromBackup",
            new
            {
                Request = new
                {
                    request.BackupPath,
                    request.ExpectedBackupSha256,
                    request.ServiceStopCheckSummary,
                    request.RunningServiceCountAtConfirmation,
                    request.ServiceStopCheckedAtUtc,
                    request.StopRunningServicesBeforeRestore,
                    request.DiffPreviewSummary
                },
                ServiceStopResult = serviceStopResult,
                ServiceStopGuard = serviceStopGuard,
                Backup = new
                {
                    BackupPath = backupPath,
                    BackupSha256 = backupSha256,
                    BackupKind = plan.BackupKind,
                    plan.Provider
                },
                Plan = new
                {
                    plan.Provider,
                    plan.BackupKind,
                    Target = plan.Target.ToString(),
                    plan.CanRestore,
                    plan.BlockReason
                },
                Drill = new
                {
                    stats.BackupKind,
                    stats.TableCount,
                    stats.RowCount,
                    stats.StatementCount,
                    stats.IntegrityStatus,
                    stats.Summary
                },
                PreRestoreBackups = preRestoreBackups
            },
            cancellationToken);
    }

    private async ValueTask<AdminServiceBulkControlResultDto?> StopRunningServicesForDatabaseRestoreAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreApplyRequestDto request,
        CancellationToken cancellationToken)
    {
        var overview = await serviceControlService.GetOverviewAsync(cancellationToken).ConfigureAwait(false);
        var runningServices = overview.Services
            .Where(static item => item.IsRunning)
            .OrderBy(static item => item.StopOrder)
            .ThenBy(static item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(static item => item.DisplayName)
            .ToArray();
        if (runningServices.Length == 0)
        {
            return null;
        }

        if (!request.StopRunningServicesBeforeRestore)
        {
            var checkedAtLocal = overview.GeneratedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            var visibleServices = string.Join("、", runningServices.Take(8));
            if (runningServices.Length > 8)
            {
                visibleServices += "等";
            }

            throw new InvalidOperationException($"数据库恢复已阻断：仍有 {runningServices.Length} 个受管服务运行（{visibleServices}，检查时间：{checkedAtLocal}）。请先到服务控制页按停止顺序停写或停服，或在恢复确认中明确勾选自动停服编排。");
        }

        var reason = "数据库恢复前自动停服：" + Path.GetFileName(request.BackupPath);
        return await serviceControlService.StopAllAsync(
            actor,
            clientIp,
            new AdminServiceBulkControlRequestDto
            {
                Reason = reason,
                Force = false
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<DatabaseRestoreServiceStopGuard> RequireNoRunningServicesForDatabaseRestoreAsync(
        bool autoStopAttempted,
        CancellationToken cancellationToken)
    {
        var overview = await serviceControlService.GetOverviewAsync(cancellationToken).ConfigureAwait(false);
        var runningServices = overview.Services
            .Where(static item => item.IsRunning)
            .OrderBy(static item => item.StopOrder)
            .ThenBy(static item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(static item => item.DisplayName)
            .ToArray();
        var checkedAtLocal = overview.GeneratedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        if (runningServices.Length == 0)
        {
            return new DatabaseRestoreServiceStopGuard(
                overview.GeneratedAtUtc,
                0,
                runningServices,
                autoStopAttempted
                    ? "服务自动停服编排通过：未发现运行中的受管服务（检查时间：" + checkedAtLocal + "）。"
                    : "服务停写硬阻断通过：未发现运行中的受管服务（检查时间：" + checkedAtLocal + "）。");
        }

        var visibleServices = string.Join("、", runningServices.Take(8));
        if (runningServices.Length > 8)
        {
            visibleServices += "等";
        }

        var summary = autoStopAttempted
            ? $"数据库恢复已阻断：自动停服后仍有 {runningServices.Length} 个受管服务运行（{visibleServices}，检查时间：{checkedAtLocal}）。请到服务控制页核查停服失败项，再重新演练并恢复。"
            : $"数据库恢复已阻断：仍有 {runningServices.Length} 个受管服务运行（{visibleServices}，检查时间：{checkedAtLocal}）。请先到服务控制页按停止顺序停写或停服，或在恢复确认中明确勾选自动停服编排。";
        throw new InvalidOperationException(summary);
    }

    private async ValueTask<AdminDatabaseBackupResultDto> BackupSqliteTablesAsync(
        string actor,
        string? clientIp,
        IReadOnlyList<string> requestedTables,
        CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("SQLite 主库文件不存在，无法按表备份。", databasePath);
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-sqlite-table-manual");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, "sqlite-selected-tables.sql");

        DatabaseTableDumpStats stats;
        try
        {
            stats = await WriteSqliteTableDumpAsync(databasePath, backupPath, requestedTables, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            TryDeleteFile(backupPath);
            throw new InvalidOperationException("SQLite 按表备份失败：" + ex.Message, ex);
        }

        var info = new FileInfo(backupPath);
        var result = new AdminDatabaseBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DatabaseName = "Mir2.db",
            Provider = "SQLite",
            RequestedFileCount = 1,
            BackedUpFileCount = 1,
            SkippedFileCount = 0,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            Tables = stats.Tables,
            Files =
            [
                new AdminBackupRecordDto
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    SourcePath = "SQLite:" + string.Join(",", stats.Tables),
                    BackupPath = backupPath,
                    Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
                    SizeBytes = info.Length
                }
            ]
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupSqliteBusinessTables",
            Target = "Database:SQLite:Tables:" + string.Join(",", stats.Tables),
            Result = "Success",
            Detail = $"已按表备份 SQLite 业务数据，表 {result.TableCount} 张，行 {result.RowCount} 条。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private async ValueTask<AdminDatabaseBackupResultDto> BackupMySqlTablesAsync(
        string actor,
        string? clientIp,
        IReadOnlyList<string> requestedTables,
        CancellationToken cancellationToken)
    {
        var source = ResolveMySqlBackupSource();
        var builder = new MySqlConnectionStringBuilder(source.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException("MySQL 连接串未声明数据库名，无法按表备份。");
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-mysql-table-manual");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, MakeSafeFileName(builder.Database) + "-selected-tables.sql");

        DatabaseTableDumpStats stats;
        try
        {
            stats = await WriteMySqlDumpAsync(builder.ConnectionString, builder.Database, backupPath, requestedTables, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is MySqlException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            TryDeleteFile(backupPath);
            throw new InvalidOperationException("MySQL 按表备份失败：" + ex.Message, ex);
        }

        var info = new FileInfo(backupPath);
        var result = new AdminDatabaseBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DatabaseName = builder.Database,
            Provider = "MySQL",
            RequestedFileCount = 1,
            BackedUpFileCount = 1,
            SkippedFileCount = 0,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            Tables = stats.Tables,
            Files =
            [
                new AdminBackupRecordDto
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    SourcePath = source.ConfigName + ":" + builder.Database + ":" + string.Join(",", stats.Tables),
                    BackupPath = backupPath,
                    Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
                    SizeBytes = info.Length
                }
            ]
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupMySqlBusinessTables",
            Target = "Database:MySQL:Tables:" + string.Join(",", stats.Tables),
            Result = "Success",
            Detail = $"已按表备份 MySQL 业务数据，数据库 {builder.Database}，表 {result.TableCount} 张，行 {result.RowCount} 条。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private async ValueTask<AdminDatabaseBackupResultDto> BackupSqliteCharacterPackageAsync(
        string actor,
        string? clientIp,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("SQLite 主库文件不存在，无法按条件备份。", databasePath);
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-sqlite-character-manual");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, "sqlite-character-" + MakeSafeFileName(condition.Value) + ".sql");

        DatabaseTableDumpStats stats;
        IReadOnlyList<CharacterBackupSubject> subjects;
        try
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString();
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            subjects = await FindSqliteCharacterBackupSubjectsAsync(connection, condition, cancellationToken).ConfigureAwait(false);
            stats = await WriteSqliteCharacterPackageDumpAsync(connection, backupPath, condition, subjects, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            TryDeleteFile(backupPath);
            throw new InvalidOperationException("SQLite 条件备份失败：" + ex.Message, ex);
        }

        var result = await BuildConditionalBackupResultAsync(
            "SQLite",
            "Mir2.db",
            "SQLite:" + condition.DisplayName,
            backupPath,
            condition,
            subjects,
            stats,
            cancellationToken).ConfigureAwait(false);

        await WriteConditionalBackupAuditAsync(actor, clientIp, result, condition, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private async ValueTask<AdminDatabaseBackupResultDto> BackupMySqlCharacterPackageAsync(
        string actor,
        string? clientIp,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        var source = ResolveMySqlBackupSource();
        var builder = new MySqlConnectionStringBuilder(source.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException("MySQL 连接串未声明数据库名，无法按条件备份。");
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-mysql-character-manual");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, MakeSafeFileName(builder.Database) + "-character-" + MakeSafeFileName(condition.Value) + ".sql");

        DatabaseTableDumpStats stats;
        IReadOnlyList<CharacterBackupSubject> subjects;
        try
        {
            await using var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            var snapshotStarted = false;
            try
            {
                await StartMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
                snapshotStarted = true;
                subjects = await FindMySqlCharacterBackupSubjectsAsync(connection, condition, cancellationToken).ConfigureAwait(false);
                stats = await WriteMySqlCharacterPackageDumpAsync(connection, builder.Database, backupPath, condition, subjects, cancellationToken).ConfigureAwait(false);
                await CommitMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
                snapshotStarted = false;
            }
            catch
            {
                if (snapshotStarted)
                {
                    await TryRollbackMySqlConsistentSnapshotAsync(connection).ConfigureAwait(false);
                }

                throw;
            }
        }
        catch (Exception ex) when (ex is MySqlException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            TryDeleteFile(backupPath);
            throw new InvalidOperationException("MySQL 条件备份失败：" + ex.Message, ex);
        }

        var result = await BuildConditionalBackupResultAsync(
            "MySQL",
            builder.Database,
            source.ConfigName + ":" + builder.Database + ":" + condition.DisplayName,
            backupPath,
            condition,
            subjects,
            stats,
            cancellationToken).ConfigureAwait(false);

        await WriteConditionalBackupAuditAsync(actor, clientIp, result, condition, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private MySqlBackupSource ResolveMySqlBackupSource()
    {
        foreach (var candidate in MySqlConfigCandidates)
        {
            var path = Path.Combine(options.BuildRoot, candidate.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = File.ReadAllText(path, Encoding.UTF8);
            var provider = ReadIniValue(text, "DataBase", "DbType");
            if (!string.Equals(provider, "MySql", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(provider, "MySQL", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var connectionString = ReadIniValue(text, "DataBase", "ConnectionString", "ConnctionString");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(candidate.Name + " 已配置 MySQL，但未声明连接串。");
            }

            return new MySqlBackupSource(candidate.Name, path, connectionString);
        }

        throw new InvalidOperationException("当前运行配置未声明 MySQL 业务库，无法执行 MySQL 备份。");
    }

    private static async ValueTask<IReadOnlyList<CharacterBackupSubject>> FindSqliteCharacterBackupSubjectsAsync(
        SqliteConnection connection,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FLD_CharName, FLD_LoginID FROM TBL_CHARACTER WHERE FLD_Deleted=0 AND "
            + QuoteSqliteIdentifier(condition.DatabaseColumn)
            + " = $value COLLATE NOCASE ORDER BY Id;";
        command.Parameters.AddWithValue("$value", condition.Value);
        return await ReadCharacterBackupSubjectsAsync(command, condition, cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<IReadOnlyList<CharacterBackupSubject>> FindMySqlCharacterBackupSubjectsAsync(
        MySqlConnection connection,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FLD_CharName, FLD_LoginID FROM TBL_CHARACTER WHERE FLD_Deleted=0 AND "
            + QuoteIdentifier(condition.DatabaseColumn)
            + " = @value ORDER BY Id;";
        command.Parameters.AddWithValue("@value", condition.Value);
        return await ReadCharacterBackupSubjectsAsync(command, condition, cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<IReadOnlyList<CharacterBackupSubject>> ReadCharacterBackupSubjectsAsync(
        DbCommand command,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        var subjects = new List<CharacterBackupSubject>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            subjects.Add(new CharacterBackupSubject(
                Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2)));
        }

        if (subjects.Count == 0)
        {
            throw new InvalidOperationException("未找到匹配的角色数据，条件：" + condition.DisplayName);
        }

        return subjects;
    }

    private static async ValueTask<DatabaseTableDumpStats> WriteSqliteCharacterPackageDumpAsync(
        SqliteConnection connection,
        string backupPath,
        ConditionalBackupCondition condition,
        IReadOnlyList<CharacterBackupSubject> subjects,
        CancellationToken cancellationToken)
    {
        var existingTables = (await GetSqliteBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var playerIds = subjects.Select(static item => (object)item.PlayerId).ToArray();
        var characterNames = subjects
            .Select(static item => item.CharacterName)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Select(static item => (object)item)
            .ToArray();
        var tables = new List<string>();
        var rowCount = 0L;

        await using var stream = File.Create(backupPath);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteLineAsync("-- LyoMir2 AdminWeb SQLite character backup").ConfigureAwait(false);
        await writer.WriteLineAsync("-- CreatedAtUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Condition: " + condition.DisplayName).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Characters: " + string.Join(", ", subjects.Select(static item => item.CharacterName))).ConfigureAwait(false);
        await writer.WriteLineAsync("PRAGMA foreign_keys=OFF;").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);

        foreach (var plan in CharacterBackupTables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!existingTables.Contains(plan.TableName))
            {
                continue;
            }

            var values = plan.UseCharacterNameFilter ? characterNames : playerIds;
            if (values.Length == 0)
            {
                continue;
            }

            await WriteSqliteCreateTableAsync(connection, writer, plan.TableName, cancellationToken).ConfigureAwait(false);
            rowCount += await WriteSqliteFilteredTableRowsAsync(connection, writer, plan.TableName, plan.FilterColumn, values, cancellationToken).ConfigureAwait(false);
            tables.Add(plan.TableName);
        }

        await writer.WriteLineAsync("PRAGMA foreign_keys=ON;").ConfigureAwait(false);
        return new DatabaseTableDumpStats(tables, rowCount);
    }

    private static async ValueTask<DatabaseTableDumpStats> WriteMySqlCharacterPackageDumpAsync(
        MySqlConnection connection,
        string databaseName,
        string backupPath,
        ConditionalBackupCondition condition,
        IReadOnlyList<CharacterBackupSubject> subjects,
        CancellationToken cancellationToken)
    {
        var existingTables = (await GetMySqlBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var playerIds = subjects.Select(static item => (object)item.PlayerId).ToArray();
        var characterNames = subjects
            .Select(static item => item.CharacterName)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Select(static item => (object)item)
            .ToArray();
        var exportPlans = CharacterBackupTables
            .Where(plan => existingTables.Contains(plan.TableName))
            .Where(plan => plan.UseCharacterNameFilter ? characterNames.Length > 0 : playerIds.Length > 0)
            .ToArray();
        var exportTableNames = exportPlans.Select(static plan => plan.TableName).ToArray();
        await EnsureMySqlTablesSupportConsistentSnapshotAsync(connection, exportTableNames, cancellationToken).ConfigureAwait(false);
        var schemaBefore = await GetMySqlCreateTableStatementsAsync(connection, exportTableNames, cancellationToken).ConfigureAwait(false);
        var tables = new List<string>();
        var rowCount = 0L;

        await using var stream = File.Create(backupPath);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteLineAsync("-- LyoMir2 AdminWeb MySQL character backup").ConfigureAwait(false);
        await writer.WriteLineAsync("-- CreatedAtUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Database: " + databaseName).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Condition: " + condition.DisplayName).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Characters: " + string.Join(", ", subjects.Select(static item => item.CharacterName))).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Consistency: REPEATABLE READ consistent snapshot before condition lookup; non-transactional tables and service writes still require a write-stop window.").ConfigureAwait(false);
        await writer.WriteLineAsync("-- SchemaGuard: table definitions are captured before export and verified after export; concurrent DDL changes abort this backup.").ConfigureAwait(false);
        await writer.WriteLineAsync("-- EngineGuard: exported tables are verified as transaction-capable engines before export; non-transactional tables abort this backup.").ConfigureAwait(false);
        await writer.WriteLineAsync("SET NAMES utf8mb4;").ConfigureAwait(false);
        await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=0;").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);

        foreach (var plan in exportPlans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var values = plan.UseCharacterNameFilter ? characterNames : playerIds;
            await WriteCreateTableAsync(writer, plan.TableName, schemaBefore[plan.TableName]).ConfigureAwait(false);
            rowCount += await WriteMySqlFilteredTableRowsAsync(connection, writer, plan.TableName, plan.FilterColumn, values, cancellationToken).ConfigureAwait(false);
            tables.Add(plan.TableName);
        }

        await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=1;").ConfigureAwait(false);
        var schemaAfter = await GetMySqlCreateTableStatementsAsync(connection, exportTableNames, cancellationToken).ConfigureAwait(false);
        EnsureMySqlSchemaUnchanged(schemaBefore, schemaAfter);
        return new DatabaseTableDumpStats(tables, rowCount);
    }

    private static async ValueTask<DatabaseRestoreDrillStats> DrillSqliteDatabaseFileAsync(
        string backupPath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var integrityCommand = connection.CreateCommand();
        integrityCommand.CommandText = "PRAGMA integrity_check;";
        var integrity = Convert.ToString(await integrityCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture)
            ?? string.Empty;
        var tableRowCounts = await GetSqliteTableRowCountsAsync(connection, cancellationToken).ConfigureAwait(false);
        var rowCount = tableRowCounts.Values.Sum();

        var passed = string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase);
        var summary = passed
            ? $"SQLite 备份文件完整性检查通过，识别 {tableRowCounts.Count} 张表、{rowCount} 条数据。"
            : "SQLite 备份文件完整性检查未通过：" + integrity;
        return new DatabaseRestoreDrillStats(
            "SQLite 数据库文件",
            tableRowCounts.Count,
            rowCount,
            0,
            passed ? "完整性检查通过" : "完整性检查未通过",
            summary,
            tableRowCounts);
    }

    private static async ValueTask<IReadOnlyDictionary<string, long>> GetSqliteTableRowCountsAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var tables = await GetSqliteBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false);
        var rowCounts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = "SELECT COUNT(*) FROM " + QuoteSqliteIdentifier(table) + ";";
            rowCounts[table] = Convert.ToInt64(await countCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
        }

        return rowCounts;
    }

    private static async ValueTask<DatabaseRestoreDrillStats> DrillSqlDumpFileAsync(
        string backupPath,
        CancellationToken cancellationToken)
    {
        var tableRowCounts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var statementCount = 0;
        await using var stream = File.OpenRead(backupPath);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("CREATE TABLE", StringComparison.OrdinalIgnoreCase))
            {
                if (TryReadSqlStatementTableName(trimmed, "CREATE TABLE", out var tableName))
                {
                    tableRowCounts.TryAdd(tableName, 0);
                }
            }

            if (trimmed.StartsWith("INSERT INTO", StringComparison.OrdinalIgnoreCase))
            {
                if (TryReadSqlStatementTableName(trimmed, "INSERT INTO", out var tableName))
                {
                    tableRowCounts[tableName] = tableRowCounts.TryGetValue(tableName, out var currentRows) ? currentRows + 1 : 1;
                }
            }

            if (trimmed.EndsWith(";", StringComparison.Ordinal))
            {
                statementCount++;
            }
        }

        var tableCount = tableRowCounts.Count;
        var rowCount = tableRowCounts.Values.Sum();
        var integrity = tableCount > 0 || rowCount > 0
            ? "SQL dump 可读取"
            : "未发现建表或数据写入语句";
        var summary = $"SQL dump 演练完成，识别 {tableCount} 张表、{rowCount} 条数据写入语句、{statementCount} 条 SQL 语句。";
        return new DatabaseRestoreDrillStats(
            "SQL dump",
            tableCount,
            rowCount,
            statementCount,
            integrity,
            summary,
            tableRowCounts);
    }

    private static bool TryReadSqlStatementTableName(string statement, string keyword, out string tableName)
    {
        tableName = string.Empty;
        if (!statement.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var index = keyword.Length;
        while (index < statement.Length && char.IsWhiteSpace(statement[index]))
        {
            index++;
        }

        if (keyword.Equals("CREATE TABLE", StringComparison.OrdinalIgnoreCase)
            && statement.AsSpan(index).StartsWith("IF NOT EXISTS".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            index += "IF NOT EXISTS".Length;
            while (index < statement.Length && char.IsWhiteSpace(statement[index]))
            {
                index++;
            }
        }

        return TryReadSqlIdentifier(statement, index, out tableName);
    }

    private static bool TryReadSqlIdentifier(string statement, int startIndex, out string identifier)
    {
        identifier = string.Empty;
        if (startIndex >= statement.Length)
        {
            return false;
        }

        var quote = statement[startIndex];
        if (quote is '`' or '"' or '[')
        {
            var endQuote = quote == '[' ? ']' : quote;
            var endIndex = statement.IndexOf(endQuote, startIndex + 1);
            if (endIndex <= startIndex + 1)
            {
                return false;
            }

            identifier = statement.Substring(startIndex + 1, endIndex - startIndex - 1);
            return !string.IsNullOrWhiteSpace(identifier);
        }

        var index = startIndex;
        while (index < statement.Length
            && !char.IsWhiteSpace(statement[index])
            && statement[index] != '('
            && statement[index] != ';')
        {
            index++;
        }

        identifier = statement[startIndex..index].Trim();
        return !string.IsNullOrWhiteSpace(identifier);
    }

    private static DatabaseRestorePlan BuildDatabaseRestorePlan(string backupPath, DatabaseRestoreDrillStats stats)
    {
        var normalized = backupPath.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');
        var extension = Path.GetExtension(backupPath);

        if (normalized.Contains("sqlite-character-manual", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("mysql-character-manual", StringComparison.OrdinalIgnoreCase))
        {
            return new DatabaseRestorePlan(
                InferProviderFromBackupPath(backupPath),
                stats.BackupKind,
                DatabaseRestoreTarget.Unsupported,
                false,
                "按账号/角色导出的角色数据包只用于核对和人工处置，不能直接当作整表恢复执行。");
        }

        if (normalized.Contains("sqlite-database-manual", StringComparison.OrdinalIgnoreCase)
            && IsSqliteDatabaseFile(backupPath))
        {
            return string.Equals(stats.IntegrityStatus, "完整性检查通过", StringComparison.OrdinalIgnoreCase)
                ? new DatabaseRestorePlan("SQLite", "SQLite 主库文件", DatabaseRestoreTarget.SqliteDatabaseFile, true, null)
                : new DatabaseRestorePlan("SQLite", "SQLite 主库文件", DatabaseRestoreTarget.SqliteDatabaseFile, false, "SQLite 备份文件完整性检查未通过，不能执行恢复。");
        }

        if (normalized.Contains("sqlite-table-manual", StringComparison.OrdinalIgnoreCase)
            && string.Equals(extension, ".sql", StringComparison.OrdinalIgnoreCase))
        {
            return stats.TableCount > 0 && stats.StatementCount > 0
                ? new DatabaseRestorePlan("SQLite", "SQLite 按表 SQL dump", DatabaseRestoreTarget.SqliteSqlDump, true, null)
                : new DatabaseRestorePlan("SQLite", "SQLite 按表 SQL dump", DatabaseRestoreTarget.SqliteSqlDump, false, "SQL dump 未识别到可恢复的表结构或写入语句。");
        }

        if ((normalized.Contains("mysql-database-manual", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("mysql-table-manual", StringComparison.OrdinalIgnoreCase))
            && string.Equals(extension, ".sql", StringComparison.OrdinalIgnoreCase))
        {
            var kind = normalized.Contains("mysql-table-manual", StringComparison.OrdinalIgnoreCase)
                ? "MySQL 按表 SQL dump"
                : "MySQL 整库 SQL dump";
            return stats.TableCount > 0 && stats.StatementCount > 0
                ? new DatabaseRestorePlan("MySQL", kind, DatabaseRestoreTarget.MySqlSqlDump, true, null)
                : new DatabaseRestorePlan("MySQL", kind, DatabaseRestoreTarget.MySqlSqlDump, false, "SQL dump 未识别到可恢复的表结构或写入语句。");
        }

        return new DatabaseRestorePlan(
            InferProviderFromBackupPath(backupPath),
            stats.BackupKind,
            DatabaseRestoreTarget.Unsupported,
            false,
            "该备份文件不是后台数据库备份入口生成的可执行恢复类型。");
    }

    private async ValueTask<AdminDatabaseRestoreDiffPreviewDto> BuildDatabaseRestoreDiffPreviewAsync(
        DatabaseRestorePlan plan,
        DatabaseRestoreDrillStats backupStats,
        CancellationToken cancellationToken)
    {
        if (!plan.CanRestore)
        {
            return CreateUnavailableDatabaseRestoreDiffPreview("当前备份不允许恢复，未生成差异预览。");
        }

        try
        {
            var currentRows = plan.Target switch
            {
                DatabaseRestoreTarget.SqliteDatabaseFile or DatabaseRestoreTarget.SqliteSqlDump =>
                    await GetCurrentSqliteTableRowCountsAsync(cancellationToken).ConfigureAwait(false),
                DatabaseRestoreTarget.MySqlSqlDump =>
                    await GetCurrentMySqlTableRowCountsAsync(cancellationToken).ConfigureAwait(false),
                _ => null
            };

            return currentRows is null
                ? CreateUnavailableDatabaseRestoreDiffPreview("当前恢复类型未接入差异预览。")
                : BuildDatabaseRestoreDiffPreview(plan.Target, backupStats.TableRows, currentRows);
        }
        catch (Exception ex) when (ex is SqliteException or MySqlException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return CreateUnavailableDatabaseRestoreDiffPreview("当前目标库读取失败，未生成差异预览：" + ex.Message);
        }
    }

    private async ValueTask<IReadOnlyDictionary<string, long>> GetCurrentSqliteTableRowCountsAsync(CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("当前 SQLite 主库文件不存在。", databasePath);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await GetSqliteTableRowCountsAsync(connection, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<IReadOnlyDictionary<string, long>> GetCurrentMySqlTableRowCountsAsync(CancellationToken cancellationToken)
    {
        var source = ResolveMySqlBackupSource();
        await using var connection = new MySqlConnection(source.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var snapshotStarted = false;
        try
        {
            await StartMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
            snapshotStarted = true;
            var rowCounts = await GetMySqlTableRowCountsAsync(connection, cancellationToken).ConfigureAwait(false);
            await CommitMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
            snapshotStarted = false;
            return rowCounts;
        }
        catch
        {
            if (snapshotStarted)
            {
                await TryRollbackMySqlConsistentSnapshotAsync(connection).ConfigureAwait(false);
            }

            throw;
        }
    }

    private static async ValueTask<IReadOnlyDictionary<string, long>> GetMySqlTableRowCountsAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        var tables = await GetMySqlBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false);
        var rowCounts = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = "SELECT COUNT(*) FROM " + QuoteIdentifier(table) + ";";
            rowCounts[table] = Convert.ToInt64(await countCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
        }

        return rowCounts;
    }

    private static AdminDatabaseRestoreDiffPreviewDto BuildDatabaseRestoreDiffPreview(
        DatabaseRestoreTarget target,
        IReadOnlyDictionary<string, long> backupRows,
        IReadOnlyDictionary<string, long> currentRows)
    {
        var replacesWholeDatabase = target == DatabaseRestoreTarget.SqliteDatabaseFile;
        var allTableNames = backupRows.Keys
            .Concat(currentRows.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var rows = new List<AdminDatabaseRestoreTableDiffDto>(allTableNames.Length);
        var matchingTableCount = 0;
        var addedTableCount = 0;
        var extraCurrentTableCount = 0;
        var changedRowCountTableCount = 0;

        foreach (var tableName in allTableNames)
        {
            var hasBackup = backupRows.TryGetValue(tableName, out var backupRowCount);
            var hasCurrent = currentRows.TryGetValue(tableName, out var currentRowCount);
            string status;
            long? rowDelta;
            if (hasBackup && hasCurrent)
            {
                matchingTableCount++;
                rowDelta = backupRowCount - currentRowCount;
                if (rowDelta == 0)
                {
                    status = "行数一致，将覆盖表结构和数据";
                }
                else
                {
                    changedRowCountTableCount++;
                    status = "行数不同，将覆盖表结构和数据";
                }
            }
            else if (hasBackup)
            {
                addedTableCount++;
                rowDelta = backupRowCount;
                status = "当前不存在，将新增";
            }
            else
            {
                extraCurrentTableCount++;
                rowDelta = -currentRowCount;
                status = replacesWholeDatabase ? "备份不存在，整库替换后不保留" : "备份不存在，SQL dump 恢复后保留";
            }

            rows.Add(new AdminDatabaseRestoreTableDiffDto
            {
                TableName = tableName,
                CurrentRowCount = hasCurrent ? currentRowCount : null,
                BackupRowCount = hasBackup ? backupRowCount : null,
                RowDelta = rowDelta,
                Status = status
            });
        }

        var currentTableCount = currentRows.Count;
        var currentTotalRows = currentRows.Values.Sum();
        var backupTableCount = backupRows.Count;
        var backupTotalRows = backupRows.Values.Sum();
        var extraTableBehavior = replacesWholeDatabase ? "张当前表会因整库替换不再保留" : "张当前表不在备份内，执行 SQL dump 时会保留";
        var summary = $"差异预览：当前目标 {currentTableCount} 张表/{currentTotalRows} 行，备份 {backupTableCount} 张表/{backupTotalRows} 行；{matchingTableCount} 张表将覆盖，{addedTableCount} 张表将新增，{changedRowCountTableCount} 张表行数不同，{extraCurrentTableCount} {extraTableBehavior}。";

        return new AdminDatabaseRestoreDiffPreviewDto
        {
            Available = true,
            Status = "表级差异预览可用",
            Summary = summary,
            CurrentTableCount = currentTableCount,
            CurrentRowCount = currentTotalRows,
            BackupTableCount = backupTableCount,
            BackupRowCount = backupTotalRows,
            MatchingTableCount = matchingTableCount,
            AddedTableCount = addedTableCount,
            ExtraCurrentTableCount = extraCurrentTableCount,
            ChangedRowCountTableCount = changedRowCountTableCount,
            Tables = rows
        };
    }

    private static AdminDatabaseRestoreDiffPreviewDto CreateUnavailableDatabaseRestoreDiffPreview(string summary)
    {
        return new AdminDatabaseRestoreDiffPreviewDto
        {
            Available = false,
            Status = "差异预览不可用",
            Summary = summary
        };
    }

    private async ValueTask<IReadOnlyList<AdminBackupRecordDto>> BackupCurrentSqliteDatabaseFilesAsync(
        string reason,
        CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        var candidateFiles = new[]
        {
            databasePath,
            databasePath + "-wal",
            databasePath + "-shm"
        };

        var backups = new List<AdminBackupRecordDto>(candidateFiles.Length);
        foreach (var path in candidateFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (File.Exists(path))
            {
                backups.Add(await backupService.BackupFileAsync(path, reason, cancellationToken).ConfigureAwait(false));
            }
        }

        return backups;
    }

    private async ValueTask<AdminBackupRecordDto> BackupCurrentMySqlDatabaseAsync(
        string reason,
        CancellationToken cancellationToken)
    {
        var source = ResolveMySqlBackupSource();
        var builder = new MySqlConnectionStringBuilder(source.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.Database))
        {
            throw new InvalidOperationException("MySQL 连接串未声明数据库名，无法创建恢复前备份。");
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-" + MakeSafeFileName(reason));
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, MakeSafeFileName(builder.Database) + "-before-restore.sql");
        await WriteMySqlDumpAsync(builder.ConnectionString, builder.Database, backupPath, null, cancellationToken).ConfigureAwait(false);

        var info = new FileInfo(backupPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = source.ConfigName + ":" + builder.Database,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private async ValueTask RestoreSqliteDatabaseFileAsync(string backupPath, CancellationToken cancellationToken)
    {
        var databasePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(options.BuildRoot, "Mir2.db"));
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath) ?? options.BuildRoot);
        TryDeleteFile(databasePath + "-wal");
        TryDeleteFile(databasePath + "-shm");

        await using (var source = File.Open(backupPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        await using (var target = File.Create(databasePath))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        var verification = await DrillSqliteDatabaseFileAsync(databasePath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(verification.IntegrityStatus, "完整性检查通过", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SQLite 主库文件已复制，但恢复后完整性检查未通过：" + verification.IntegrityStatus);
        }
    }

    private async ValueTask<int> RestoreSqliteDumpAsync(string backupPath, CancellationToken cancellationToken)
    {
        var databasePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(options.BuildRoot, "Mir2.db"));
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath) ?? options.BuildRoot);
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var executedStatements = 0;
        await foreach (var statement in ReadSqlStatementsAsync(backupPath, cancellationToken).ConfigureAwait(false))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            executedStatements++;
        }

        var verification = await DrillSqliteDatabaseFileAsync(databasePath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(verification.IntegrityStatus, "完整性检查通过", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SQLite dump 已执行，但恢复后完整性检查未通过：" + verification.IntegrityStatus);
        }

        return executedStatements;
    }

    private async ValueTask<int> RestoreMySqlDumpAsync(string backupPath, CancellationToken cancellationToken)
    {
        var source = ResolveMySqlBackupSource();
        await using var connection = new MySqlConnection(source.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var executedStatements = 0;
        await foreach (var statement in ReadSqlStatementsAsync(backupPath, cancellationToken).ConfigureAwait(false))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.CommandTimeout = 120;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            executedStatements++;
        }

        return executedStatements;
    }

    private static async IAsyncEnumerable<string> ReadSqlStatementsAsync(
        string path,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var builder = new StringBuilder();
        var inSingleQuote = false;
        var inDoubleQuote = false;
        var inBacktick = false;

        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmedStart = line.TrimStart();
            if (!inSingleQuote
                && !inDoubleQuote
                && !inBacktick
                && (trimmedStart.Length == 0 || trimmedStart.StartsWith("--", StringComparison.Ordinal)))
            {
                continue;
            }

            for (var index = 0; index < line.Length; index++)
            {
                var ch = line[index];
                builder.Append(ch);

                if (inSingleQuote && ch == '\\' && index + 1 < line.Length)
                {
                    builder.Append(line[index + 1]);
                    index++;
                    continue;
                }

                if (ch == '\'' && !inDoubleQuote && !inBacktick)
                {
                    if (inSingleQuote && index + 1 < line.Length && line[index + 1] == '\'')
                    {
                        builder.Append(line[index + 1]);
                        index++;
                        continue;
                    }

                    inSingleQuote = !inSingleQuote;
                    continue;
                }

                if (ch == '"' && !inSingleQuote && !inBacktick)
                {
                    if (inDoubleQuote && index + 1 < line.Length && line[index + 1] == '"')
                    {
                        builder.Append(line[index + 1]);
                        index++;
                        continue;
                    }

                    inDoubleQuote = !inDoubleQuote;
                    continue;
                }

                if (ch == '`' && !inSingleQuote && !inDoubleQuote)
                {
                    inBacktick = !inBacktick;
                    continue;
                }

                if (ch == ';' && !inSingleQuote && !inDoubleQuote && !inBacktick)
                {
                    var statement = builder.ToString().Trim();
                    builder.Clear();
                    if (!string.IsNullOrWhiteSpace(statement))
                    {
                        yield return statement;
                    }
                }
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
            }
        }

        var tail = builder.ToString().Trim();
        if (!string.IsNullOrWhiteSpace(tail))
        {
            yield return tail;
        }
    }

    private static string BuildDatabaseRestoreSummary(
        DatabaseRestorePlan plan,
        DatabaseRestoreDrillStats stats,
        int executedStatements,
        int preRestoreBackupCount)
    {
        return plan.Target switch
        {
            DatabaseRestoreTarget.SqliteDatabaseFile => $"已从 SQLite 主库备份文件恢复 Mir2.db；恢复前备份 {preRestoreBackupCount} 个当前数据库文件，恢复后覆盖 {stats.TableCount} 张表、{stats.RowCount} 条数据。",
            DatabaseRestoreTarget.SqliteSqlDump => $"已执行 SQLite SQL dump 恢复；恢复前备份 {preRestoreBackupCount} 个当前数据库文件，执行 {executedStatements} 条 SQL，涉及 {stats.TableCount} 张表、{stats.RowCount} 条写入语句。",
            DatabaseRestoreTarget.MySqlSqlDump => $"已执行 MySQL SQL dump 恢复；恢复前导出当前库备份 {preRestoreBackupCount} 个文件，执行 {executedStatements} 条 SQL，涉及 {stats.TableCount} 张表、{stats.RowCount} 条写入语句。",
            _ => "数据库恢复已执行。"
        };
    }

    private static async ValueTask StartMySqlConsistentSnapshotAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        await ExecuteMySqlNonQueryAsync(connection, "SET SESSION TRANSACTION ISOLATION LEVEL REPEATABLE READ;", cancellationToken).ConfigureAwait(false);
        await ExecuteMySqlNonQueryAsync(connection, "START TRANSACTION WITH CONSISTENT SNAPSHOT;", cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask CommitMySqlConsistentSnapshotAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        await ExecuteMySqlNonQueryAsync(connection, "COMMIT;", cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask TryRollbackMySqlConsistentSnapshotAsync(MySqlConnection connection)
    {
        try
        {
            await ExecuteMySqlNonQueryAsync(connection, "ROLLBACK;", CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original backup failure; rollback is best-effort after connection errors.
        }
    }

    private static async ValueTask ExecuteMySqlNonQueryAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<DatabaseTableDumpStats> WriteMySqlDumpAsync(
        string connectionString,
        string databaseName,
        string backupPath,
        IReadOnlyList<string>? selectedTables,
        CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var snapshotStarted = false;
        try
        {
            await StartMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
            snapshotStarted = true;
            var existingTables = await GetMySqlBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false);
            var tables = selectedTables is null
                ? existingTables
                : SelectExistingTables(existingTables, selectedTables, "MySQL");
            await EnsureMySqlTablesSupportConsistentSnapshotAsync(connection, tables, cancellationToken).ConfigureAwait(false);
            var schemaBefore = await GetMySqlCreateTableStatementsAsync(connection, tables, cancellationToken).ConfigureAwait(false);
            var rowCount = 0L;
            await using var stream = File.Create(backupPath);
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteLineAsync("-- LyoMir2 AdminWeb MySQL backup").ConfigureAwait(false);
            await writer.WriteLineAsync("-- CreatedAtUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync("-- Database: " + databaseName).ConfigureAwait(false);
            await writer.WriteLineAsync("-- Consistency: REPEATABLE READ consistent snapshot before table enumeration; non-transactional tables and service writes still require a write-stop window.").ConfigureAwait(false);
            await writer.WriteLineAsync("-- SchemaGuard: table definitions are captured before export and verified after export; concurrent DDL changes abort this backup.").ConfigureAwait(false);
            await writer.WriteLineAsync("-- EngineGuard: exported tables are verified as transaction-capable engines before export; non-transactional tables abort this backup.").ConfigureAwait(false);
            await writer.WriteLineAsync("SET NAMES utf8mb4;").ConfigureAwait(false);
            await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=0;").ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);

            foreach (var table in tables)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await WriteCreateTableAsync(writer, table, schemaBefore[table]).ConfigureAwait(false);
                rowCount += await WriteTableRowsAsync(connection, writer, table, cancellationToken).ConfigureAwait(false);
            }

            await writer.WriteLineAsync("SET FOREIGN_KEY_CHECKS=1;").ConfigureAwait(false);
            var existingTablesAfter = await GetMySqlBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false);
            var tablesAfter = selectedTables is null
                ? existingTablesAfter
                : SelectTablesByPreviousSelection(existingTablesAfter, tables);
            EnsureMySqlTableSetUnchanged(tables, tablesAfter);
            var schemaAfter = await GetMySqlCreateTableStatementsAsync(connection, tables, cancellationToken).ConfigureAwait(false);
            EnsureMySqlSchemaUnchanged(schemaBefore, schemaAfter);
            await CommitMySqlConsistentSnapshotAsync(connection, cancellationToken).ConfigureAwait(false);
            snapshotStarted = false;
            return new DatabaseTableDumpStats(tables, rowCount);
        }
        catch
        {
            if (snapshotStarted)
            {
                await TryRollbackMySqlConsistentSnapshotAsync(connection).ConfigureAwait(false);
            }

            TryDeleteFile(backupPath);
            throw;
        }
    }

    private static async ValueTask<IReadOnlyList<string>> GetMySqlBaseTablesAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        var tables = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SHOW FULL TABLES WHERE Table_type = 'BASE TABLE';";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private static async ValueTask EnsureMySqlTablesSupportConsistentSnapshotAsync(
        MySqlConnection connection,
        IReadOnlyList<string> tableNames,
        CancellationToken cancellationToken)
    {
        var tableEngines = await GetMySqlTableEnginesAsync(connection, tableNames, cancellationToken).ConfigureAwait(false);
        var nonTransactionalTables = tableEngines
            .Where(static table => !MySqlSnapshotConsistentEngines.Contains(table.Engine))
            .ToArray();
        if (nonTransactionalTables.Length == 0)
        {
            return;
        }

        throw new InvalidOperationException("MySQL 备份涉及非事务表，无法保证 REPEATABLE READ 一致读，已放弃备份。非事务表："
            + FormatMySqlTableEngines(nonTransactionalTables)
            + "。请先安排业务停写停服并使用人工受控备份，或将表迁移到支持一致读快照的事务引擎后再由后台备份。");
    }

    private static async ValueTask<IReadOnlyList<MySqlTableEngineInfo>> GetMySqlTableEnginesAsync(
        MySqlConnection connection,
        IReadOnlyList<string> tableNames,
        CancellationToken cancellationToken)
    {
        var requestedTables = tableNames.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (requestedTables.Length == 0)
        {
            return Array.Empty<MySqlTableEngineInfo>();
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TABLE_NAME, COALESCE(ENGINE, '') FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE' AND TABLE_NAME IN ("
            + AddInParameters(command, requestedTables.Select(static table => (object)table).ToArray())
            + ");";
        var engines = new Dictionary<string, MySqlTableEngineInfo>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var tableName = reader.GetString(0);
            var engine = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            engines[tableName] = new MySqlTableEngineInfo(tableName, engine);
        }

        var missingTables = requestedTables.Where(table => !engines.ContainsKey(table)).ToArray();
        if (missingTables.Length > 0)
        {
            throw new InvalidOperationException("MySQL 表引擎信息在备份期间不可读取，已放弃备份。变化表：" + FormatMySqlChangedTables(missingTables) + "。请停止 DDL 后重新备份。");
        }

        return requestedTables.Select(table => engines[table]).ToArray();
    }

    private static async ValueTask<IReadOnlyDictionary<string, string>> GetMySqlCreateTableStatementsAsync(
        MySqlConnection connection,
        IReadOnlyList<string> tableNames,
        CancellationToken cancellationToken)
    {
        var statements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tableName in tableNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var command = connection.CreateCommand();
            command.CommandText = "SHOW CREATE TABLE " + QuoteIdentifier(tableName) + ";";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("MySQL 表结构在备份期间不可读取，已放弃备份。变化表：" + tableName + "。请停止 DDL 后重新备份。");
            }

            statements[tableName] = reader.GetString(1);
        }

        return statements;
    }

    private static IReadOnlyList<string> SelectTablesByPreviousSelection(
        IReadOnlyList<string> existingTables,
        IReadOnlyList<string> previousSelection)
    {
        var lookup = existingTables.ToDictionary(static item => item, static item => item, StringComparer.OrdinalIgnoreCase);
        var selected = new List<string>(previousSelection.Count);
        foreach (var table in previousSelection)
        {
            if (lookup.TryGetValue(table, out var actual))
            {
                selected.Add(actual);
            }
        }

        return selected;
    }

    private static void EnsureMySqlTableSetUnchanged(
        IReadOnlyList<string> beforeTables,
        IReadOnlyList<string> afterTables)
    {
        var before = beforeTables.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var after = afterTables.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removed = beforeTables.Where(table => !after.Contains(table)).Select(static table => table + "(已移除)").ToArray();
        var added = afterTables.Where(table => !before.Contains(table)).Select(static table => table + "(新增)").ToArray();
        if (removed.Length == 0 && added.Length == 0)
        {
            return;
        }

        throw new InvalidOperationException("MySQL 表清单在备份期间发生变化，已放弃备份。变化表：" + FormatMySqlChangedTables(removed.Concat(added)) + "。请停止 DDL 后重新备份。");
    }

    private static void EnsureMySqlSchemaUnchanged(
        IReadOnlyDictionary<string, string> schemaBefore,
        IReadOnlyDictionary<string, string> schemaAfter)
    {
        var changedTables = new List<string>();
        foreach (var pair in schemaBefore)
        {
            if (!schemaAfter.TryGetValue(pair.Key, out var afterStatement)
                || !string.Equals(NormalizeMySqlSchemaSignature(pair.Value), NormalizeMySqlSchemaSignature(afterStatement), StringComparison.Ordinal))
            {
                changedTables.Add(pair.Key);
            }
        }

        if (changedTables.Count > 0)
        {
            throw new InvalidOperationException("MySQL 表结构在备份期间发生变化，已放弃备份。变化表：" + FormatMySqlChangedTables(changedTables) + "。请停止 DDL 后重新备份。");
        }
    }

    private static string NormalizeMySqlSchemaSignature(string createStatement)
    {
        return System.Text.RegularExpressions.Regex.Replace(
            createStatement.Trim(),
            @"\sAUTO_INCREMENT=\d+",
            " AUTO_INCREMENT=<value>",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }

    private static string FormatMySqlChangedTables(IEnumerable<string> tableNames)
    {
        var names = tableNames.Take(8).ToArray();
        return string.Join("、", names) + (tableNames.Skip(8).Any() ? " 等" : string.Empty);
    }

    private static string FormatMySqlTableEngines(IEnumerable<MySqlTableEngineInfo> tableEngines)
    {
        var names = tableEngines
            .Select(static table => table.TableName + "(" + FormatMySqlEngineName(table.Engine) + ")")
            .Take(9)
            .ToArray();
        return string.Join("、", names.Take(8)) + (names.Length > 8 ? " 等" : string.Empty);
    }

    private static string FormatMySqlEngineName(string engine)
    {
        return string.IsNullOrWhiteSpace(engine) ? "未知引擎" : engine;
    }

    private static async ValueTask WriteCreateTableAsync(
        StreamWriter writer,
        string tableName,
        string createStatement)
    {
        await writer.WriteLineAsync("DROP TABLE IF EXISTS " + QuoteIdentifier(tableName) + ";").ConfigureAwait(false);
        await writer.WriteLineAsync(createStatement + ";").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);
    }

    private static async ValueTask<long> WriteTableRowsAsync(
        MySqlConnection connection,
        StreamWriter writer,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM " + QuoteIdentifier(tableName) + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(index => QuoteIdentifier(reader.GetName(index)))
            .ToArray();
        var rowCount = 0L;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new string[reader.FieldCount];
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = FormatMySqlLiteral(reader.GetValue(index));
            }

            await writer.WriteLineAsync("INSERT INTO "
                + QuoteIdentifier(tableName)
                + " ("
                + string.Join(", ", columns)
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        if (rowCount > 0)
        {
            await writer.WriteLineAsync().ConfigureAwait(false);
        }

        return rowCount;
    }

    private static async ValueTask<long> WriteMySqlFilteredTableRowsAsync(
        MySqlConnection connection,
        StreamWriter writer,
        string tableName,
        string filterColumn,
        IReadOnlyList<object> filterValues,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM "
            + QuoteIdentifier(tableName)
            + " WHERE "
            + QuoteIdentifier(filterColumn)
            + " IN ("
            + AddInParameters(command, filterValues)
            + ");";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(index => QuoteIdentifier(reader.GetName(index)))
            .ToArray();
        var rowCount = 0L;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new string[reader.FieldCount];
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = FormatMySqlLiteral(reader.GetValue(index));
            }

            await writer.WriteLineAsync("INSERT INTO "
                + QuoteIdentifier(tableName)
                + " ("
                + string.Join(", ", columns)
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        if (rowCount > 0)
        {
            await writer.WriteLineAsync().ConfigureAwait(false);
        }

        return rowCount;
    }

    private static async ValueTask<DatabaseTableDumpStats> WriteSqliteTableDumpAsync(
        string databasePath,
        string backupPath,
        IReadOnlyList<string> selectedTables,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        var existingTables = await GetSqliteBaseTablesAsync(connection, cancellationToken).ConfigureAwait(false);
        var tables = SelectExistingTables(existingTables, selectedTables, "SQLite");
        var rowCount = 0L;

        await using var stream = File.Create(backupPath);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteLineAsync("-- LyoMir2 AdminWeb SQLite table backup").ConfigureAwait(false);
        await writer.WriteLineAsync("-- CreatedAtUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
        await writer.WriteLineAsync("-- Database: Mir2.db").ConfigureAwait(false);
        await writer.WriteLineAsync("PRAGMA foreign_keys=OFF;").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);

        foreach (var table in tables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await WriteSqliteCreateTableAsync(connection, writer, table, cancellationToken).ConfigureAwait(false);
            rowCount += await WriteSqliteTableRowsAsync(connection, writer, table, cancellationToken).ConfigureAwait(false);
        }

        await writer.WriteLineAsync("PRAGMA foreign_keys=ON;").ConfigureAwait(false);
        return new DatabaseTableDumpStats(tables, rowCount);
    }

    private static async ValueTask<IReadOnlyList<string>> GetSqliteBaseTablesAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        var tables = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private static async ValueTask WriteSqliteCreateTableAsync(
        SqliteConnection connection,
        StreamWriter writer,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT sql FROM sqlite_master WHERE type = 'table' AND name = $name;";
        command.Parameters.AddWithValue("$name", tableName);
        var schema = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        if (!string.IsNullOrWhiteSpace(schema))
        {
            await writer.WriteLineAsync("DROP TABLE IF EXISTS " + QuoteSqliteIdentifier(tableName) + ";").ConfigureAwait(false);
            await writer.WriteLineAsync(schema.TrimEnd(';') + ";").ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);
        }
    }

    private static async ValueTask<long> WriteSqliteTableRowsAsync(
        SqliteConnection connection,
        StreamWriter writer,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM " + QuoteSqliteIdentifier(tableName) + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(index => QuoteSqliteIdentifier(reader.GetName(index)))
            .ToArray();
        var rowCount = 0L;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new string[reader.FieldCount];
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = FormatSqliteLiteral(reader.GetValue(index));
            }

            await writer.WriteLineAsync("INSERT INTO "
                + QuoteSqliteIdentifier(tableName)
                + " ("
                + string.Join(", ", columns)
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        if (rowCount > 0)
        {
            await writer.WriteLineAsync().ConfigureAwait(false);
        }

        return rowCount;
    }

    private static async ValueTask<long> WriteSqliteFilteredTableRowsAsync(
        SqliteConnection connection,
        StreamWriter writer,
        string tableName,
        string filterColumn,
        IReadOnlyList<object> filterValues,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM "
            + QuoteSqliteIdentifier(tableName)
            + " WHERE "
            + QuoteSqliteIdentifier(filterColumn)
            + " IN ("
            + AddInParameters(command, filterValues)
            + ");";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(index => QuoteSqliteIdentifier(reader.GetName(index)))
            .ToArray();
        var rowCount = 0L;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new string[reader.FieldCount];
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = FormatSqliteLiteral(reader.GetValue(index));
            }

            await writer.WriteLineAsync("INSERT INTO "
                + QuoteSqliteIdentifier(tableName)
                + " ("
                + string.Join(", ", columns)
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        if (rowCount > 0)
        {
            await writer.WriteLineAsync().ConfigureAwait(false);
        }

        return rowCount;
    }

    private static string FormatMySqlLiteral(object value)
    {
        if (value is null || value is DBNull)
        {
            return "NULL";
        }

        return value switch
        {
            byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
            bool boolean => boolean ? "1" : "0",
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal
                => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL",
            DateTime dateTime => "'" + dateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            DateTimeOffset dateTimeOffset => "'" + dateTimeOffset.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            _ => "'" + EscapeMySqlString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty) + "'"
        };
    }

    private static string EscapeMySqlString(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("'", "\\'", StringComparison.Ordinal)
            .Replace("\0", "\\0", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal);
    }

    private static string FormatSqliteLiteral(object value)
    {
        if (value is null || value is DBNull)
        {
            return "NULL";
        }

        return value switch
        {
            byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
            bool boolean => boolean ? "1" : "0",
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal
                => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL",
            DateTime dateTime => "'" + dateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            DateTimeOffset dateTimeOffset => "'" + dateTimeOffset.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            _ => "'" + EscapeSqliteString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty) + "'"
        };
    }

    private static string EscapeSqliteString(string value)
    {
        return value.Replace("'", "''", StringComparison.Ordinal);
    }

    private static string QuoteIdentifier(string identifier)
    {
        return "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private static string QuoteSqliteIdentifier(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray();
        return string.IsNullOrWhiteSpace(value) ? "mysql-database" : new string(chars);
    }

    private static string NormalizeProvider(string? provider)
    {
        var value = (provider ?? string.Empty).Trim();
        if (string.Equals(value, "SQLite", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            return "SQLite";
        }

        if (string.Equals(value, "MySQL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "MySql", StringComparison.OrdinalIgnoreCase))
        {
            return "MySQL";
        }

        throw new InvalidOperationException("请选择 SQLite 或 MySQL 作为按表备份来源。");
    }

    private static ConditionalBackupCondition NormalizeConditionalBackupRequest(string? conditionKind, string? value)
    {
        var normalizedValue = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedValue))
        {
            throw new InvalidOperationException("请输入账号或角色名。");
        }

        if (normalizedValue.Length > 64 || normalizedValue.Any(char.IsControl))
        {
            throw new InvalidOperationException("账号或角色名长度或字符不符合要求。");
        }

        var kind = (conditionKind ?? string.Empty).Trim();
        if (string.Equals(kind, "Account", StringComparison.OrdinalIgnoreCase)
            || string.Equals(kind, "账号", StringComparison.OrdinalIgnoreCase))
        {
            return new ConditionalBackupCondition(
                "Account",
                "FLD_LoginID",
                normalizedValue,
                "账号=" + normalizedValue);
        }

        if (string.Equals(kind, "CharacterName", StringComparison.OrdinalIgnoreCase)
            || string.Equals(kind, "Character", StringComparison.OrdinalIgnoreCase)
            || string.Equals(kind, "角色", StringComparison.OrdinalIgnoreCase))
        {
            return new ConditionalBackupCondition(
                "CharacterName",
                "FLD_CharName",
                normalizedValue,
                "角色=" + normalizedValue);
        }

        throw new InvalidOperationException("条件类型只支持账号或角色名。");
    }

    private static IReadOnlyList<string> NormalizeRequestedTables(IReadOnlyList<string>? tableNames)
    {
        var tables = (tableNames ?? Array.Empty<string>())
            .Select(static item => (item ?? string.Empty).Trim())
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (tables.Length == 0)
        {
            throw new InvalidOperationException("请至少选择一张需要备份的业务表。");
        }

        if (tables.Length > MaxTableBackupCount)
        {
            throw new InvalidOperationException($"单次最多按表备份 {MaxTableBackupCount} 张表，请拆分后再执行。");
        }

        var invalid = tables.Where(static item => !IsSafeTableName(item)).ToArray();
        if (invalid.Length > 0)
        {
            throw new InvalidOperationException("表名包含不支持的字符：" + string.Join("，", invalid));
        }

        return tables;
    }

    private static IReadOnlyList<string> SelectExistingTables(
        IReadOnlyList<string> existingTables,
        IReadOnlyList<string> requestedTables,
        string provider)
    {
        var lookup = existingTables.ToDictionary(static item => item, static item => item, StringComparer.OrdinalIgnoreCase);
        var selected = new List<string>(requestedTables.Count);
        var missing = new List<string>();
        foreach (var table in requestedTables)
        {
            if (lookup.TryGetValue(table, out var actual))
            {
                selected.Add(actual);
            }
            else
            {
                missing.Add(table);
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(provider + " 数据库中未找到表：" + string.Join("，", missing));
        }

        return selected;
    }

    private static bool IsSafeTableName(string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName) || tableName.Length > 128)
        {
            return false;
        }

        if (!IsIdentifierStart(tableName[0]))
        {
            return false;
        }

        return tableName.All(static ch => char.IsLetterOrDigit(ch) || ch == '_');
    }

    private static bool IsIdentifierStart(char ch)
    {
        return char.IsLetter(ch) || ch == '_';
    }

    private static string AddInParameters(DbCommand command, IReadOnlyList<object> values)
    {
        if (values.Count == 0)
        {
            throw new InvalidOperationException("筛选条件不能为空。");
        }

        var parameterNames = new string[values.Count];
        for (var index = 0; index < values.Count; index++)
        {
            var parameterName = "@p" + index.ToString(CultureInfo.InvariantCulture);
            var parameter = command.CreateParameter();
            parameter.ParameterName = parameterName;
            parameter.Value = values[index];
            command.Parameters.Add(parameter);
            parameterNames[index] = parameterName;
        }

        return string.Join(", ", parameterNames);
    }

    private async ValueTask<AdminDatabaseBackupResultDto> BuildConditionalBackupResultAsync(
        string provider,
        string databaseName,
        string sourcePath,
        string backupPath,
        ConditionalBackupCondition condition,
        IReadOnlyList<CharacterBackupSubject> subjects,
        DatabaseTableDumpStats stats,
        CancellationToken cancellationToken)
    {
        var info = new FileInfo(backupPath);
        var characterSummary = string.Join("，", subjects.Select(static item => string.IsNullOrWhiteSpace(item.CharacterName) ? item.PlayerId.ToString(CultureInfo.InvariantCulture) : item.CharacterName));
        return new AdminDatabaseBackupResultDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            DatabaseName = databaseName,
            Provider = provider,
            RequestedFileCount = 1,
            BackedUpFileCount = 1,
            SkippedFileCount = 0,
            TableCount = stats.TableCount,
            RowCount = stats.RowCount,
            Tables = stats.Tables,
            BackupScope = "角色数据包",
            Condition = condition.DisplayName + "；匹配角色：" + characterSummary,
            Files =
            [
                new AdminBackupRecordDto
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    SourcePath = sourcePath,
                    BackupPath = backupPath,
                    Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
                    SizeBytes = info.Length
                }
            ]
        };
    }

    private async ValueTask WriteConditionalBackupAuditAsync(
        string actor,
        string? clientIp,
        AdminDatabaseBackupResultDto result,
        ConditionalBackupCondition condition,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.CreatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "BackupBusinessDatabaseByCondition",
            Target = "Database:" + result.Provider + ":CharacterPackage:" + condition.DisplayName,
            Result = "Success",
            Detail = $"已按条件备份{result.Provider}角色数据包，{result.Condition}，表 {result.TableCount} 张，行 {result.RowCount} 条。",
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);
    }

    private static string InferProviderFromBackupPath(string backupPath)
    {
        var normalized = backupPath.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');
        if (normalized.Contains("mysql-", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("-mysql", StringComparison.OrdinalIgnoreCase))
        {
            return "MySQL";
        }

        if (normalized.Contains("sqlite-", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("-sqlite", StringComparison.OrdinalIgnoreCase)
            || IsSqliteDatabaseFile(backupPath))
        {
            return "SQLite";
        }

        return "未知";
    }

    private static bool IsSqliteDatabaseFile(string backupPath)
    {
        return string.Equals(Path.GetFileName(backupPath), "Mir2.db", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetExtension(backupPath), ".db", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ReadIniValue(string text, string section, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = ReadIniValue(text, section, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string? ReadIniValue(string text, string section, string key)
    {
        var inSection = false;
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                inSection = trimmed[1..^1].Equals(section, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inSection)
            {
                continue;
            }

            var equals = trimmed.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            if (trimmed[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[(equals + 1)..].Trim();
            }
        }

        return null;
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private sealed record MySqlBackupSource(string ConfigName, string ConfigPath, string ConnectionString);

    private sealed record DatabaseTableDumpStats(IReadOnlyList<string> Tables, long RowCount)
    {
        public int TableCount => Tables.Count;
    }

    private sealed record CharacterBackupTablePlan(string TableName, string FilterColumn, bool UseCharacterNameFilter);

    private sealed record CharacterBackupSubject(long PlayerId, string CharacterName, string Account);

    private sealed record ConditionalBackupCondition(string Kind, string DatabaseColumn, string Value, string DisplayName);

    private sealed record MySqlTableEngineInfo(string TableName, string Engine);

    private sealed record DatabaseRestoreDrillStats(
        string BackupKind,
        int TableCount,
        long RowCount,
        int StatementCount,
        string IntegrityStatus,
        string Summary,
        IReadOnlyDictionary<string, long> TableRows);

    private sealed record DatabaseRestorePlan(
        string Provider,
        string BackupKind,
        DatabaseRestoreTarget Target,
        bool CanRestore,
        string? BlockReason);

    private sealed record DatabaseRestoreServiceStopGuard(
        DateTimeOffset CheckedAtUtc,
        int RunningServiceCount,
        IReadOnlyList<string> RunningServices,
        string Summary);

    private enum DatabaseRestoreTarget
    {
        Unsupported,
        SqliteDatabaseFile,
        SqliteSqlDump,
        MySqlSqlDump
    }
}
