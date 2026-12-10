using AdminContracts;

namespace AdminCore;

public interface IAdminAuditLogMaintenance
{
    ValueTask<AdminAuditBackupDto> BackupAsync(string actor, string? clientIp = null, CancellationToken cancellationToken = default);

    ValueTask<AdminAuditRestorePreviewDto> PreviewRestoreAsync(
        AdminAuditRestorePreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminAuditRestoreResultDto> RestoreAsync(
        string actor,
        string? clientIp,
        AdminAuditRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default);
}
