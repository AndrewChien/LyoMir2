using AdminContracts;

namespace AdminCore;

public interface IAdminConfigRestoreService
{
    ValueTask<AdminConfigRestorePreviewDto> PreviewAsync(
        AdminConfigRestorePreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigRestoreResultDto> RestoreAsync(
        string actor,
        string? clientIp,
        AdminConfigRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigRestoreBatchPreviewDto> PreviewBatchAsync(
        AdminConfigRestoreBatchPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminConfigRestoreBatchResultDto> RestoreBatchAsync(
        string actor,
        string? clientIp,
        AdminConfigRestoreBatchApplyRequestDto request,
        CancellationToken cancellationToken = default);
}
