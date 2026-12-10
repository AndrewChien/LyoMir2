using AdminContracts;

namespace DBSvr
{
    public sealed class DbsRuntimeTuningService
    {
        public DatabaseServerRuntimeTuningSnapshotDto GetSnapshot() =>
            PlayDataSaveBatchSizeRuntime.GetSnapshot();

        public DatabaseServerRuntimeTuningPreviewDto Preview(DatabaseServerRuntimeTuningUpdateRequestDto request) =>
            PlayDataSaveBatchSizeRuntime.Preview(request);

        public DatabaseServerRuntimeTuningUpdateResultDto Update(DatabaseServerRuntimeTuningUpdateRequestDto request) =>
            PlayDataSaveBatchSizeRuntime.Update(request);
    }
}
