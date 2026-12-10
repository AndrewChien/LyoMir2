using AdminContracts;

namespace AdminCore;

public interface IAdminRobotModuleService
{
    ValueTask<AdminRobotModuleOverviewDto> GetOverviewAsync(GameServerAdminRobotListDto? runtimeRobots = null, IReadOnlyList<AdminRuntimeSnapshotRecordDto>? recentSnapshots = null, IReadOnlyList<AdminAuditLogEntryDto>? recentAuditLogs = null, AdminRobotLatestSaveErrorDto? latestSaveError = null, CancellationToken cancellationToken = default);

    ValueTask<AdminRobotRuntimeStateSnapshotDto> ReadRuntimeStateSnapshotAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminTextFilePreviewDto> ReadPreviewAsync(string fullPath, CancellationToken cancellationToken = default);

    ValueTask<AdminTextFileDocumentDto> ReadDocumentAsync(string fullPath, CancellationToken cancellationToken = default);

    ValueTask<AdminStructuredTableDocumentDto> ReadStructuredAsync(string fullPath, CancellationToken cancellationToken = default);

    ValueTask<AdminRobotDispositionLedgerDto> GetDispositionLedgerAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminRobotDispositionRecordDto> UpsertDispositionAsync(
        string actor,
        string? clientIp,
        AdminRobotDispositionUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationBatchLedgerDto> GetOperationBatchLedgerAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationBatchRecordDto> UpsertOperationBatchAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationBatchUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotModuleSaveResultDto> SaveStructuredAsync(
        string actor,
        string? clientIp,
        AdminRobotStructuredSaveRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotModuleSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminRobotModuleSaveRequestDto request,
        CancellationToken cancellationToken = default);
}
