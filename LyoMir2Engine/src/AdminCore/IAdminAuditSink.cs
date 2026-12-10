using AdminContracts;

namespace AdminCore;

public interface IAdminAuditSink
{
    ValueTask AppendAsync(AdminAuditRecordDto record, CancellationToken cancellationToken = default);
}
