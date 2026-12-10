using AdminContracts;

namespace AdminCore;

public interface IAdminAccountManagementService
{
    ValueTask<AdminAccountSearchResultDto> SearchAccountsAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminAccountDetailDto> GetAccountAsync(
        string account,
        CancellationToken cancellationToken = default);

    ValueTask<AdminAccountOperationResultDto> ChangeStatusAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountStatusChangeRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminAccountOperationResultDto> ChangePasswordAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountPasswordChangeRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminAccountOperationResultDto> AddRemarkAsync(
        string actor,
        string? clientIp,
        string account,
        AdminAccountRemarkRequestDto request,
        CancellationToken cancellationToken = default);
}
