using AdminContracts;

namespace GameSvr;

public sealed class GameAdminRuntimeTuningService
{
    public GameServerRuntimeTuningSnapshotDto GetSnapshot() =>
        GetEngine().GetRuntimeTuningSnapshot();

    public GameServerRuntimeTuningPreviewDto Preview(GameServerRuntimeTuningUpdateRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return GetEngine().PreviewRuntimeTuning(request);
    }

    public GameServerRuntimeTuningUpdateResultDto Update(GameServerRuntimeTuningUpdateRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return GetEngine().RequestRuntimeTuningUpdate(request);
    }

    private static UserEngine GetEngine() =>
        M2Share.UserEngine
        ?? throw new InvalidOperationException("GameSvr 世界引擎尚未初始化，运行参数暂不可用。");
}
