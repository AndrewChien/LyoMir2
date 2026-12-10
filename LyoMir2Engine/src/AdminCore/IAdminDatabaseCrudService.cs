using AdminContracts;

namespace AdminCore;

public interface IAdminDatabaseCrudService
{
    ValueTask<AdminDatabaseCrudOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseTableRowsDto> GetRowsAsync(
        AdminDatabaseTableRowsRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseRowMutationResultDto> InsertRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowMutationRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseRowMutationResultDto> UpdateRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowMutationRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminDatabaseRowMutationResultDto> DeleteRowAsync(
        string actor,
        string? clientIp,
        AdminDatabaseRowDeleteRequestDto request,
        CancellationToken cancellationToken = default);
}
