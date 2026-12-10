using AdminContracts;

namespace AdminCore;

public interface IAdminBackupHistoryReader
{
    ValueTask<AdminBackupHistoryPageDto> GetRecentAsync(int take, CancellationToken cancellationToken = default);
}
