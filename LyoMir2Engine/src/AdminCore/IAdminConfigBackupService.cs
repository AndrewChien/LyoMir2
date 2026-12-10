using AdminContracts;

namespace AdminCore;

public interface IAdminConfigBackupService
{
    ValueTask<AdminConfigBackupResultDto> BackupRobotConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigBackupResultDto> BackupRuntimeConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigBackupResultDto> BackupAdminSecurityConfigAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigBackupResultDto> BackupEnvirConfigsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken = default);
}
