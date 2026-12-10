using AdminContracts;

namespace AdminCore;

public interface IAdminStartupCheckService
{
    ValueTask<AdminStartupCheckDto> CheckAsync(CancellationToken cancellationToken = default);
}
