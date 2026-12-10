using AdminContracts;

namespace AdminCore;

public interface IAdminSecretService
{
    ValueTask<AdminSecretOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminSecretUpdatePreviewDto> PreviewSecretUpdateAsync(
        AdminSecretUpdatePreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminSecretUpdateResultDto> UpdateSecretAsync(
        string actor,
        string? clientIp,
        AdminSecretUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminSecretResetResultDto> ResetManagementKeyAsync(string actor, string? clientIp, string challengeId, CancellationToken cancellationToken = default);
}
