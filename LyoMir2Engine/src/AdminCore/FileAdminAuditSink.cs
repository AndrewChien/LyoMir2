using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;

namespace AdminCore;

public sealed class FileAdminAuditSink : IAdminAuditSink, IAdminAuditLogReader, IAdminAuditLogMaintenance
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly string[] AuditFileNames = ["admin-audit.jsonl", "admin-audit.db", "admin-audit.db-wal", "admin-audit.db-shm"];
    private const string JsonAuditFileName = "admin-audit.jsonl";
    private const string DatabaseAuditFileName = "admin-audit.db";

    private readonly AdminProjectOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);

    public FileAdminAuditSink(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask AppendAsync(AdminAuditRecordDto record, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await AppendUnlockedAsync(record, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminAuditLogPageDto> GetRecentAsync(int take, CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take, 1, 500);
        await EnsureDatabaseAsync(cancellationToken).ConfigureAwait(false);

        var items = new List<AdminAuditLogEntryDto>();
        await using var connection = OpenConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, occurred_at_utc, actor, client_ip, action, target, result, detail, before_snapshot, after_snapshot, diff, exception
            FROM admin_audit_log
            ORDER BY id DESC
            LIMIT $take;
            """;
        command.Parameters.AddWithValue("$take", take);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new AdminAuditLogEntryDto
            {
                Id = reader.GetInt64(0),
                OccurredAtUtc = DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                Actor = reader.GetString(2),
                ClientIp = reader.IsDBNull(3) ? null : reader.GetString(3),
                Action = reader.GetString(4),
                Target = reader.GetString(5),
                Result = reader.GetString(6),
                Detail = reader.IsDBNull(7) ? null : reader.GetString(7),
                BeforeSnapshot = reader.IsDBNull(8) ? null : reader.GetString(8),
                AfterSnapshot = reader.IsDBNull(9) ? null : reader.GetString(9),
                Diff = reader.IsDBNull(10) ? null : reader.GetString(10),
                Exception = reader.IsDBNull(11) ? null : reader.GetString(11)
            });
        }

        return new AdminAuditLogPageDto
        {
            Take = take,
            TotalCount = items.Count,
            Items = items
        };
    }

    public async ValueTask<AdminAuditLogPageDto> SearchAsync(AdminAuditLogQueryDto query, CancellationToken cancellationToken = default)
    {
        query ??= new AdminAuditLogQueryDto();
        var take = Math.Clamp(query.Take, 1, 5000);
        await EnsureDatabaseAsync(cancellationToken).ConfigureAwait(false);

        var whereParts = new List<string>();
        var parameters = new List<(string Name, object Value)>();
        if (query.FromUtc.HasValue)
        {
            whereParts.Add("occurred_at_utc >= $fromUtc");
            parameters.Add(("$fromUtc", query.FromUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
        }

        if (query.ToUtc.HasValue)
        {
            whereParts.Add("occurred_at_utc <= $toUtc");
            parameters.Add(("$toUtc", query.ToUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
        }

        var keyword = (query.Keyword ?? string.Empty).Trim();
        if (keyword.Length > 0)
        {
            whereParts.Add("""
                (actor LIKE $keyword
                    OR client_ip LIKE $keyword
                    OR action LIKE $keyword
                    OR target LIKE $keyword
                    OR result LIKE $keyword
                    OR detail LIKE $keyword
                    OR diff LIKE $keyword
                    OR exception LIKE $keyword)
                """);
            parameters.Add(("$keyword", "%" + keyword + "%"));
        }

        var scopeParts = new List<string>();
        var targetPrefix = (query.TargetPrefix ?? string.Empty).Trim();
        if (targetPrefix.Length > 0)
        {
            scopeParts.Add("target LIKE $targetPrefix");
            parameters.Add(("$targetPrefix", targetPrefix + "%"));
        }

        var actionPrefixes = (query.ActionPrefixes ?? Array.Empty<string>())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        for (var i = 0; i < actionPrefixes.Length; i++)
        {
            var parameterName = "$actionPrefix" + i;
            scopeParts.Add("action LIKE " + parameterName);
            parameters.Add((parameterName, actionPrefixes[i] + "%"));
        }

        if (scopeParts.Count > 0)
        {
            whereParts.Add("(" + string.Join(" OR ", scopeParts) + ")");
        }

        var whereSql = whereParts.Count == 0
            ? string.Empty
            : " WHERE " + string.Join(" AND ", whereParts);

        await using var connection = OpenConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM admin_audit_log" + whereSql + ";";
        AddParameters(countCommand, parameters);
        var total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);

        var items = new List<AdminAuditLogEntryDto>();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, occurred_at_utc, actor, client_ip, action, target, result, detail, before_snapshot, after_snapshot, diff, exception
            FROM admin_audit_log
            """
            + whereSql
            + """

            ORDER BY id DESC
            LIMIT $take;
            """;
        AddParameters(command, parameters);
        command.Parameters.AddWithValue("$take", take);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new AdminAuditLogEntryDto
            {
                Id = reader.GetInt64(0),
                OccurredAtUtc = DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                Actor = reader.GetString(2),
                ClientIp = reader.IsDBNull(3) ? null : reader.GetString(3),
                Action = reader.GetString(4),
                Target = reader.GetString(5),
                Result = reader.GetString(6),
                Detail = reader.IsDBNull(7) ? null : reader.GetString(7),
                BeforeSnapshot = reader.IsDBNull(8) ? null : reader.GetString(8),
                AfterSnapshot = reader.IsDBNull(9) ? null : reader.GetString(9),
                Diff = reader.IsDBNull(10) ? null : reader.GetString(10),
                Exception = reader.IsDBNull(11) ? null : reader.GetString(11)
            });
        }

        return new AdminAuditLogPageDto
        {
            Take = take,
            TotalCount = total,
            FromUtc = query.FromUtc?.ToUniversalTime(),
            ToUtc = query.ToUtc?.ToUniversalTime(),
            Items = items
        };
    }

    public async ValueTask<AdminAuditBackupDto> BackupAsync(string actor, string? clientIp = null, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await AppendUnlockedAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                Action = "AuditBackup",
                Target = options.AuditLogRoot,
                Result = "Started"
            }, cancellationToken).ConfigureAwait(false);

            var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            var backupDirectory = Path.Combine(options.BackupRoot, "AdminAudit", timestamp);
            Directory.CreateDirectory(backupDirectory);

            var records = new List<AdminBackupRecordDto>();
            foreach (var sourcePath in GetExistingAuditFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var backupPath = Path.Combine(backupDirectory, Path.GetFileName(sourcePath));
                File.Copy(sourcePath, backupPath, overwrite: true);
                var info = new FileInfo(backupPath);
                records.Add(new AdminBackupRecordDto
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    SourcePath = sourcePath,
                    BackupPath = backupPath,
                    Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
                    SizeBytes = info.Length
                });
            }

            await AppendUnlockedAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                Action = "AuditBackup",
                Target = backupDirectory,
                Result = "Success",
                Detail = "Files=" + records.Count
            }, cancellationToken).ConfigureAwait(false);

            return new AdminAuditBackupDto
            {
                CreatedAtUtc = DateTimeOffset.UtcNow,
                BackupDirectory = backupDirectory,
                Files = records
            };
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminAuditRestorePreviewDto> PreviewRestoreAsync(
        AdminAuditRestorePreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await BuildRestorePreviewAsync(request.BackupDirectory, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<AdminAuditRestoreResultDto> RestoreAsync(
        string actor,
        string? clientIp,
        AdminAuditRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var preview = await BuildRestorePreviewAsync(request.BackupDirectory, cancellationToken).ConfigureAwait(false);
            if (!preview.CanRestore)
            {
                throw new InvalidOperationException(preview.BlockReason ?? "当前旧备份批次不能恢复。");
            }

            if (!string.IsNullOrWhiteSpace(request.ExpectedBackupSha256Summary)
                && !string.Equals(request.ExpectedBackupSha256Summary.Trim(), preview.BackupSha256Summary, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("旧备份文件校验摘要已变化，请重新预览后再恢复。");
            }

            IReadOnlyList<AdminBackupRecordDto> preRestoreBackups = Array.Empty<AdminBackupRecordDto>();
            try
            {
                SqliteConnection.ClearAllPools();
                preRestoreBackups = await BackupCurrentAuditFilesAsync(cancellationToken).ConfigureAwait(false);

                Directory.CreateDirectory(options.AuditLogRoot);
                var restoredFileCount = 0;
                var removedCurrentFileCount = 0;
                foreach (var file in preview.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var currentPath = GetAuditFilePath(file.FileName);
                    if (file.BackupExists)
                    {
                        await CopyFileAsync(file.BackupPath, currentPath, cancellationToken).ConfigureAwait(false);
                        restoredFileCount++;
                    }
                    else if (File.Exists(currentPath))
                    {
                        File.SetAttributes(currentPath, FileAttributes.Normal);
                        File.Delete(currentPath);
                        removedCurrentFileCount++;
                    }
                }

                SqliteConnection.ClearAllPools();
                var result = new AdminAuditRestoreResultDto
                {
                    RestoredAtUtc = DateTimeOffset.UtcNow,
                    BackupDirectory = preview.BackupDirectory,
                    AuditLogRoot = preview.AuditLogRoot,
                    BackupSha256Summary = preview.BackupSha256Summary,
                    PreRestoreBackups = preRestoreBackups,
                    RestoredFileCount = restoredFileCount,
                    RemovedCurrentFileCount = removedCurrentFileCount,
                    Summary = $"已从旧备份批次恢复 {restoredFileCount} 个文件；恢复前备份 {preRestoreBackups.Count} 个当前旧文件。",
                    Files = preview.Files
                };

                await AppendUnlockedAsync(new AdminAuditRecordDto
                {
                    OccurredAtUtc = result.RestoredAtUtc,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                    ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                    Action = "AuditRestore",
                    Target = preview.BackupDirectory,
                    Result = "Success",
                    Detail = result.Summary,
                    BeforeSnapshot = JsonSerializer.Serialize(preRestoreBackups, JsonOptions),
                    AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
                    Diff = "BackupSha256Summary=" + preview.BackupSha256Summary
                }, cancellationToken).ConfigureAwait(false);

                return result;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await TryAppendRestoreFailureAsync(actor, clientIp, preview.BackupDirectory, preRestoreBackups, ex, cancellationToken).ConfigureAwait(false);
                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private string JsonLogPath => Path.Combine(options.AuditLogRoot, "admin-audit.jsonl");

    private string DatabasePath => Path.Combine(options.AuditLogRoot, "admin-audit.db");

    private async ValueTask AppendUnlockedAsync(AdminAuditRecordDto record, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(options.AuditLogRoot);
        var line = JsonSerializer.Serialize(record) + Environment.NewLine;
        await File.AppendAllTextAsync(JsonLogPath, line, cancellationToken).ConfigureAwait(false);
        await AppendSqliteAsync(record, cancellationToken).ConfigureAwait(false);
    }

    private SqliteConnection OpenConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        };
        return new SqliteConnection(builder.ToString());
    }

    private static void AddParameters(SqliteCommand command, IReadOnlyList<(string Name, object Value)> parameters)
    {
        foreach (var parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }
    }

    private async ValueTask AppendSqliteAsync(AdminAuditRecordDto record, CancellationToken cancellationToken)
    {
        await EnsureDatabaseAsync(cancellationToken).ConfigureAwait(false);
        await using var connection = OpenConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO admin_audit_log (occurred_at_utc, actor, client_ip, action, target, result, detail, before_snapshot, after_snapshot, diff, exception)
            VALUES ($occurredAtUtc, $actor, $clientIp, $action, $target, $result, $detail, $beforeSnapshot, $afterSnapshot, $diff, $exception);
            """;
        command.Parameters.AddWithValue("$occurredAtUtc", record.OccurredAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$actor", record.Actor ?? string.Empty);
        command.Parameters.AddWithValue("$clientIp", (object?)record.ClientIp ?? DBNull.Value);
        command.Parameters.AddWithValue("$action", record.Action ?? string.Empty);
        command.Parameters.AddWithValue("$target", record.Target ?? string.Empty);
        command.Parameters.AddWithValue("$result", record.Result ?? string.Empty);
        command.Parameters.AddWithValue("$detail", (object?)record.Detail ?? DBNull.Value);
        command.Parameters.AddWithValue("$beforeSnapshot", (object?)record.BeforeSnapshot ?? DBNull.Value);
        command.Parameters.AddWithValue("$afterSnapshot", (object?)record.AfterSnapshot ?? DBNull.Value);
        command.Parameters.AddWithValue("$diff", (object?)record.Diff ?? DBNull.Value);
        command.Parameters.AddWithValue("$exception", (object?)record.Exception ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask EnsureDatabaseAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(options.AuditLogRoot);
        await using var connection = OpenConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS admin_audit_log (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                occurred_at_utc TEXT NOT NULL,
                actor TEXT NOT NULL,
                client_ip TEXT NULL,
                action TEXT NOT NULL,
                target TEXT NOT NULL,
                result TEXT NOT NULL,
                detail TEXT NULL,
                before_snapshot TEXT NULL,
                after_snapshot TEXT NULL,
                diff TEXT NULL,
                exception TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_admin_audit_log_occurred_at_utc ON admin_audit_log (occurred_at_utc);
            CREATE INDEX IF NOT EXISTS ix_admin_audit_log_actor ON admin_audit_log (actor);
            CREATE INDEX IF NOT EXISTS ix_admin_audit_log_action ON admin_audit_log (action);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(connection, "client_ip", cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(connection, "before_snapshot", cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(connection, "after_snapshot", cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(connection, "diff", cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(connection, "exception", cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask EnsureColumnAsync(SqliteConnection connection, string columnName, CancellationToken cancellationToken)
    {
        await using (var checkCommand = connection.CreateCommand())
        {
            checkCommand.CommandText = "PRAGMA table_info(admin_audit_log);";
            await using var reader = await checkCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (reader.GetString(1).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
        }

        await using var alterCommand = connection.CreateCommand();
        alterCommand.CommandText = "ALTER TABLE admin_audit_log ADD COLUMN " + columnName + " TEXT NULL;";
        await alterCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private IEnumerable<string> GetExistingAuditFiles()
    {
        var candidates = AuditFileNames.Select(GetAuditFilePath);

        return candidates.Where(File.Exists).ToArray();
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private async ValueTask<AdminAuditRestorePreviewDto> BuildRestorePreviewAsync(
        string backupDirectory,
        CancellationToken cancellationToken)
    {
        var safeBackupDirectory = ResolveAuditBackupDirectory(backupDirectory);
        var backupExists = Directory.Exists(safeBackupDirectory);
        var files = new List<AdminAuditRestoreFileDto>(AuditFileNames.Length);
        foreach (var fileName in AuditFileNames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentPath = GetAuditFilePath(fileName);
            var backupPath = Path.Combine(safeBackupDirectory, fileName);
            var current = await ReadFileMetadataAsync(currentPath, cancellationToken).ConfigureAwait(false);
            var backup = backupExists
                ? await ReadFileMetadataAsync(backupPath, cancellationToken).ConfigureAwait(false)
                : AuditFileMetadata.Empty;
            files.Add(new AdminAuditRestoreFileDto
            {
                FileName = fileName,
                CurrentPath = currentPath,
                BackupPath = backupPath,
                CurrentExists = current.Exists,
                BackupExists = backup.Exists,
                CurrentSizeBytes = current.SizeBytes,
                BackupSizeBytes = backup.SizeBytes,
                CurrentSha256 = current.Sha256,
                BackupSha256 = backup.Sha256
            });
        }

        var blockReason = await BuildRestoreBlockReasonAsync(backupExists, files, safeBackupDirectory, cancellationToken).ConfigureAwait(false);
        var backupFileCount = files.Count(static file => file.BackupExists);
        var currentFileCount = files.Count(static file => file.CurrentExists);
        var backupSizeBytes = files.Sum(static file => file.BackupSizeBytes);
        var currentSizeBytes = files.Sum(static file => file.CurrentSizeBytes);

        return new AdminAuditRestorePreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            BackupDirectory = safeBackupDirectory,
            AuditLogRoot = options.AuditLogRoot,
            BackupExists = backupExists,
            BackupFileCount = backupFileCount,
            CurrentFileCount = currentFileCount,
            BackupSizeBytes = backupSizeBytes,
            CurrentSizeBytes = currentSizeBytes,
            BackupSha256Summary = BuildSha256Summary(files, useBackupHash: true),
            CurrentSha256Summary = BuildSha256Summary(files, useBackupHash: false),
            Impact = "将用该批次中的记录 JSONL、SQLite 旧数据及附属 WAL/SHM 文件覆盖当前后台结果区；执行前会先备份当前旧文件，恢复完成后会追加新的 AuditRestore 执行结果。",
            CanRestore = blockReason is null,
            BlockReason = blockReason,
            Files = files
        };
    }

    private async ValueTask<string?> BuildRestoreBlockReasonAsync(
        bool backupExists,
        IReadOnlyList<AdminAuditRestoreFileDto> files,
        string safeBackupDirectory,
        CancellationToken cancellationToken)
    {
        if (!backupExists)
        {
            return "旧备份批次目录不存在。";
        }

        if (!files.Any(static file => file.BackupExists))
        {
            return "旧备份批次内没有可恢复文件。";
        }

        if (!files.Any(static file => string.Equals(file.FileName, JsonAuditFileName, StringComparison.OrdinalIgnoreCase) && file.BackupExists))
        {
            return "旧备份批次缺少 admin-audit.jsonl，不能作为完整记录恢复点。";
        }

        var databaseFile = files.FirstOrDefault(static file => string.Equals(file.FileName, DatabaseAuditFileName, StringComparison.OrdinalIgnoreCase));
        if (databaseFile is null || !databaseFile.BackupExists)
        {
            return "旧备份批次缺少 admin-audit.db，不能作为完整记录恢复点。";
        }

        return await ValidateAuditDatabaseBackupAsync(Path.Combine(safeBackupDirectory, DatabaseAuditFileName), cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<string?> ValidateAuditDatabaseBackupAsync(string databasePath, CancellationToken cancellationToken)
    {
        try
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly,
                Cache = SqliteCacheMode.Private
            };
            await using var connection = new SqliteConnection(builder.ToString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using (var quickCheckCommand = connection.CreateCommand())
            {
                quickCheckCommand.CommandText = "PRAGMA quick_check;";
                var quickCheck = (await quickCheckCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))?.ToString();
                if (!string.Equals(quickCheck, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    return "记录 SQLite 备份完整性检查未通过：" + quickCheck;
                }
            }

            await using var tableCommand = connection.CreateCommand();
            tableCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'admin_audit_log';";
            var count = Convert.ToInt32(await tableCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
            return count > 0 ? null : "记录 SQLite 备份缺少 admin_audit_log 表，不能恢复。";
        }
        catch (Exception ex) when (ex is SqliteException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return "记录 SQLite 备份无法打开或检查失败：" + ex.Message;
        }
    }

    private string ResolveAuditBackupDirectory(string backupDirectory)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            throw new ArgumentException("旧备份批次目录不能为空。", nameof(backupDirectory));
        }

        var auditBackupRoot = Path.Combine(options.BackupRoot, "AdminAudit");
        var candidate = Path.IsPathRooted(backupDirectory)
            ? backupDirectory
            : Path.Combine(options.BackupRoot, backupDirectory);
        var safeBackupDirectory = AdminPathGuard.RequirePathUnderRoot(auditBackupRoot, candidate);
        var safeAuditBackupRoot = Path.GetFullPath(auditBackupRoot);
        if (string.Equals(safeBackupDirectory, safeAuditBackupRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("请选择具体的旧备份批次目录。");
        }

        return safeBackupDirectory;
    }

    private async ValueTask<IReadOnlyList<AdminBackupRecordDto>> BackupCurrentAuditFilesAsync(CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, "AdminAuditRestore", timestamp);
        Directory.CreateDirectory(backupDirectory);

        var records = new List<AdminBackupRecordDto>();
        foreach (var sourcePath in GetExistingAuditFiles())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var backupPath = Path.Combine(backupDirectory, Path.GetFileName(sourcePath));
            await CopyFileAsync(sourcePath, backupPath, cancellationToken).ConfigureAwait(false);
            var info = new FileInfo(backupPath);
            records.Add(new AdminBackupRecordDto
            {
                CreatedAtUtc = DateTimeOffset.UtcNow,
                SourcePath = sourcePath,
                BackupPath = backupPath,
                Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
                SizeBytes = info.Length
            });
        }

        return records;
    }

    private async ValueTask TryAppendRestoreFailureAsync(
        string actor,
        string? clientIp,
        string backupDirectory,
        IReadOnlyList<AdminBackupRecordDto> preRestoreBackups,
        Exception exception,
        CancellationToken cancellationToken)
    {
        try
        {
            await AppendUnlockedAsync(new AdminAuditRecordDto
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
                Action = "AuditRestore",
                Target = backupDirectory,
                Result = "Failed",
                Detail = "结果区恢复失败；恢复前备份数=" + preRestoreBackups.Count,
                BeforeSnapshot = JsonSerializer.Serialize(preRestoreBackups, JsonOptions),
                Exception = exception.Message
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception appendException) when (appendException is not OperationCanceledException)
        {
        }
    }

    private static async ValueTask<AuditFileMetadata> ReadFileMetadataAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return AuditFileMetadata.Empty;
        }

        var info = new FileInfo(path);
        return new AuditFileMetadata(
            Exists: true,
            SizeBytes: info.Length,
            Sha256: await ComputeSha256Async(path, cancellationToken).ConfigureAwait(false));
    }

    private static string BuildSha256Summary(IReadOnlyList<AdminAuditRestoreFileDto> files, bool useBackupHash)
    {
        var parts = files
            .Where(file => useBackupHash ? file.BackupExists : file.CurrentExists)
            .Select(file => file.FileName + "=" + (useBackupHash ? file.BackupSha256 : file.CurrentSha256))
            .OrderBy(static item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return string.Join(";", parts);
    }

    private string GetAuditFilePath(string fileName)
    {
        return Path.Combine(options.AuditLogRoot, fileName);
    }

    private static async ValueTask CopyFileAsync(string sourcePath, string targetPath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath) ?? ".");
        if (File.Exists(targetPath))
        {
            File.SetAttributes(targetPath, FileAttributes.Normal);
        }

        await using (var source = File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        await using (var target = File.Open(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        File.SetAttributes(targetPath, FileAttributes.Normal);
    }

    private sealed record AuditFileMetadata(bool Exists, long SizeBytes, string Sha256)
    {
        public static AuditFileMetadata Empty { get; } = new(false, 0, string.Empty);
    }
}
