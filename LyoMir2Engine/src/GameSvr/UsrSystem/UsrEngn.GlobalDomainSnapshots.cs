using GameSvr.Scripting;

namespace GameSvr
{
    public partial class UserEngine
    {
        private const int GlobalRankingSnapshotIntervalMilliseconds = 10_000;
        private int _globalRankingSnapshotTick;

        private void PublishGlobalRankingSnapshot(int currentTick)
        {
            if (currentTick - _globalRankingSnapshotTick < GlobalRankingSnapshotIntervalMilliseconds)
            {
                return;
            }

            _globalRankingSnapshotTick = currentTick;
            ScriptRankingService.PublishOnlineSnapshot(m_PlayObjectList);
        }
    }
}
