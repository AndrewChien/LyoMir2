using AdminContracts;

namespace AdminCore;

public interface IAdminRuntimeConfigService
{
    ValueTask<AdminRuntimeConfigOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminRuntimeConfigPreviewDto> PreviewAsync(
        AdminRuntimeConfigPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRuntimeDatabaseConnectionPreviewDto> PreviewDatabaseConnectionAsync(
        AdminRuntimeDatabaseConnectionPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRuntimeConfigSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminRuntimeConfigPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRuntimeDatabaseConnectionSaveResultDto> SaveDatabaseConnectionAsync(
        string actor,
        string? clientIp,
        AdminRuntimeDatabaseConnectionPreviewRequestDto request,
        CancellationToken cancellationToken = default);
}
