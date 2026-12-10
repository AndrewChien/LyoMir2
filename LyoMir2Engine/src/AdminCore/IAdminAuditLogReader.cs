using AdminContracts;

namespace AdminCore;

public interface IAdminAuditLogReader
{
    ValueTask<AdminAuditLogPageDto> GetRecentAsync(int take, CancellationToken cancellationToken = default);

    ValueTask<AdminAuditLogPageDto> SearchAsync(AdminAuditLogQueryDto query, CancellationToken cancellationToken = default);
}
