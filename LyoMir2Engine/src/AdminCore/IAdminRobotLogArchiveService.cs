using AdminContracts;

namespace AdminCore;

public interface IAdminRobotLogArchiveService
{
    ValueTask<AdminRobotLogArchiveDto> GetArchiveAsync(int take = 500, CancellationToken cancellationToken = default);

    ValueTask<AdminRobotLogArchiveCaptureResultDto> AppendObservedAsync(
        string actor,
        IReadOnlyList<AdminRobotLogArchiveEntryDto> entries,
        CancellationToken cancellationToken = default);
}
