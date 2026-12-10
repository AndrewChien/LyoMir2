using AdminContracts;

namespace AdminCore;

public interface IAdminServiceControlService
{
    ValueTask<AdminServiceControlOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminServiceControlResultDto> StartAsync(
        string actor,
        string? clientIp,
        AdminServiceControlRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminServiceBulkControlResultDto> StartAllAsync(
        string actor,
        string? clientIp,
        AdminServiceBulkControlRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminServiceControlResultDto> StopAsync(
        string actor,
        string? clientIp,
        AdminServiceControlRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminServiceBulkControlResultDto> StopAllAsync(
        string actor,
        string? clientIp,
        AdminServiceBulkControlRequestDto request,
        CancellationToken cancellationToken = default);
}
