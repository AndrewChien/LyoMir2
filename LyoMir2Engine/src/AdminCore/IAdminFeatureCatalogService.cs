using AdminContracts;

namespace AdminCore;

public interface IAdminFeatureCatalogService
{
    ValueTask<AdminFeatureCatalogDto> GenerateAsync(CancellationToken cancellationToken = default);
}
