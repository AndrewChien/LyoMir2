using AdminContracts;

namespace AdminCore;

public interface IAdminOperationApprovalService
{
    ValueTask<AdminOperationApprovalLedgerDto> GetLedgerAsync(AdminOperationApprovalQueryDto query, CancellationToken cancellationToken = default);

    ValueTask<AdminOperationApprovalRecordDto> UpsertAsync(
        string actor,
        string? clientIp,
        AdminOperationApprovalUpdateRequestDto request,
        CancellationToken cancellationToken = default);
}
