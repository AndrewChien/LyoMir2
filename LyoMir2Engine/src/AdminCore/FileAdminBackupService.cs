using System.Security.Cryptography;
using AdminContracts;

namespace AdminCore;

public sealed class FileAdminBackupService : IAdminBackupService
{
    private readonly AdminProjectOptions options;

    public FileAdminBackupService(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask<AdminBackupRecordDto> BackupFileAsync(string sourcePath, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("备份源路径不能为空。", nameof(sourcePath));
        }

        var fullSourcePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, sourcePath);
        if (!File.Exists(fullSourcePath))
        {
            throw new FileNotFoundException("备份源文件不存在。", fullSourcePath);
        }

        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var safeReason = MakeSafeName(string.IsNullOrWhiteSpace(reason) ? "manual" : reason);
        var relative = GetBackupRelativePath(fullSourcePath);

        var backupPath = Path.Combine(options.BackupRoot, timestamp + "-" + safeReason, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath) ?? options.BackupRoot);

        await using (var source = File.OpenRead(fullSourcePath))
        await using (var target = File.Create(backupPath))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        var info = new FileInfo(backupPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = fullSourcePath,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string MakeSafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray();
        return new string(chars);
    }

    private string GetBackupRelativePath(string fullSourcePath)
    {
        var buildRelative = Path.GetRelativePath(options.BuildRoot, fullSourcePath);
        if (!buildRelative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(buildRelative))
        {
            return buildRelative;
        }

        return Path.GetFileName(fullSourcePath);
    }
}
