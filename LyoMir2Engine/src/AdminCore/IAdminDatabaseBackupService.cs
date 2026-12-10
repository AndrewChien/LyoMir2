using AdminContracts;

namespace AdminCore;

public interface IAdminDatabaseBackupService
{
    ValueTask<AdminDatabaseBackupResultDto> BackupSqliteDatabaseAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseBackupResultDto> BackupMySqlDatabaseAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseBackupResultDto> BackupDatabaseTablesAsync(
        string actor,
        string? clientIp,
        AdminDatabaseTableBackupRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseBackupResultDto> BackupDatabaseByConditionAsync(
        string actor,
        string? clientIp,
        AdminDatabaseConditionalBackupRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseRestoreDrillResultDto> DrillDatabaseRestoreAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreDrillRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseRestoreResultDto> RestoreDatabaseAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default);
}
