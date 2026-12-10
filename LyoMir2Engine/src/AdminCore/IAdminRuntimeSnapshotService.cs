using AdminContracts;

namespace AdminCore;

public interface IAdminRuntimeSnapshotService
{
    ValueTask<AdminRuntimeSnapshotRecordDto> CreateSnapshotAsync(
        string actor,
        string? clientIp,
        string service,
        string category,
        string target,
        string action,
        object payload,
        CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<AdminRuntimeSnapshotRecordDto>> GetRecentSnapshotsAsync(
        string service,
        int take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRuntimeSnapshotPayloadDto> ReadSnapshotAsync(
        string snapshotId,
        CancellationToken cancellationToken = default);
}
