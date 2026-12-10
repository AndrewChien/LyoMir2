using AdminContracts;

namespace AdminCore;

public interface IAdminBackupService
{
    ValueTask<AdminBackupRecordDto> BackupFileAsync(string sourcePath, string reason, CancellationToken cancellationToken = default);
}
