using AdminContracts;

namespace AdminCore;

public sealed class FileAdminBackupHistoryReader : IAdminBackupHistoryReader
{
    private readonly AdminProjectOptions options;

    public FileAdminBackupHistoryReader(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public ValueTask<AdminBackupHistoryPageDto> GetRecentAsync(int take, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var backupRoot = Path.GetFullPath(options.BackupRoot);
        if (!Directory.Exists(backupRoot))
        {
            return ValueTask.FromResult(new AdminBackupHistoryPageDto
            {
                BackupRoot = backupRoot,
                TotalCount = 0,
                Items = Array.Empty<AdminBackupHistoryEntryDto>()
            });
        }

        var normalizedTake = Math.Clamp(take, 1, 500);
        var files = Directory.EnumerateFiles(backupRoot, "*", SearchOption.AllDirectories)
            .Select(path => BuildEntry(backupRoot, path))
            .OrderByDescending(entry => entry.CreatedAtUtc)
            .Take(normalizedTake)
            .ToArray();

        return ValueTask.FromResult(new AdminBackupHistoryPageDto
        {
            BackupRoot = backupRoot,
            TotalCount = files.Length,
            Items = files
        });
    }

    private static AdminBackupHistoryEntryDto BuildEntry(string backupRoot, string path)
    {
        var info = new FileInfo(path);
        var relative = Path.GetRelativePath(backupRoot, path);
        var parts = relative.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        var batchName = parts.Length > 0 ? parts[0] : string.Empty;
        if (parts.Length >= 2 && string.Equals(parts[0], "AdminAudit", StringComparison.OrdinalIgnoreCase))
        {
            batchName = "AdminAudit/" + parts[1];
        }

        return new AdminBackupHistoryEntryDto
        {
            CreatedAtUtc = info.CreationTimeUtc > DateTime.MinValue ? info.CreationTimeUtc : info.LastWriteTimeUtc,
            BackupKind = Classify(relative),
            BatchName = batchName,
            RelativePath = relative,
            BackupPath = path,
            SizeBytes = info.Length
        };
    }

    private static string Classify(string relativePath)
    {
        var parts = relativePath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        var rootSegment = parts.Length > 0 ? parts[0] : string.Empty;
        if (string.Equals(rootSegment, "AdminAudit", StringComparison.OrdinalIgnoreCase))
        {
            return "旧备份";
        }

        if (string.Equals(rootSegment, "AdminAuditRestore", StringComparison.OrdinalIgnoreCase))
        {
            return "记录恢复前备份";
        }

        if (string.Equals(rootSegment, "RuntimeSnapshots", StringComparison.OrdinalIgnoreCase))
        {
            return "运行态恢复点";
        }

        if (relativePath.Contains("sqlite-database-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("mysql-database-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("sqlite-table-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("mysql-table-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("sqlite-character-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("mysql-character-manual", StringComparison.OrdinalIgnoreCase)
            || relativePath.EndsWith("Mir2.db", StringComparison.OrdinalIgnoreCase)
            || relativePath.EndsWith("Mir2.db-wal", StringComparison.OrdinalIgnoreCase)
            || relativePath.EndsWith("Mir2.db-shm", StringComparison.OrdinalIgnoreCase))
        {
            return "数据库备份";
        }

        return "配置文件备份";
    }
}
