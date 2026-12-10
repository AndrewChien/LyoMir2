using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private bool m_boScriptMonsterApprSnapshot;
        private ushort m_wScriptMonsterOriginalAppr;
        private int m_dwScriptMonsterApprExpireTick;

        public bool HasScriptMonsterApprSnapshot => m_boScriptMonsterApprSnapshot;

        public void SetScriptMonsterAppr(ushort appr, int durationMinutes)
        {
            if (durationMinutes > 0)
            {
                EnsureScriptMonsterApprSnapshot();
                m_dwScriptMonsterApprExpireTick = GetScriptMonsterApprExpireTick(durationMinutes);
            }
            else
            {
                ClearScriptMonsterApprSnapshot();
            }

            m_wAppr = appr;
            FeatureChanged();
        }

        public bool ClearExpiredScriptMonsterAppr()
        {
            if (!m_boScriptMonsterApprSnapshot
                || m_dwScriptMonsterApprExpireTick <= 0
                || HUtil32.GetTickCount() < m_dwScriptMonsterApprExpireTick)
            {
                return false;
            }

            RestoreScriptMonsterApprSnapshot();
            return true;
        }

        public bool RestoreScriptMonsterApprSnapshot()
        {
            if (!m_boScriptMonsterApprSnapshot)
            {
                return false;
            }

            m_wAppr = m_wScriptMonsterOriginalAppr;
            ClearScriptMonsterApprSnapshot();
            FeatureChanged();
            return true;
        }

        private void EnsureScriptMonsterApprSnapshot()
        {
            if (m_boScriptMonsterApprSnapshot)
            {
                return;
            }

            m_boScriptMonsterApprSnapshot = true;
            m_wScriptMonsterOriginalAppr = m_wAppr;
        }

        private void ClearScriptMonsterApprSnapshot()
        {
            m_boScriptMonsterApprSnapshot = false;
            m_wScriptMonsterOriginalAppr = 0;
            m_dwScriptMonsterApprExpireTick = 0;
        }

        private static int GetScriptMonsterApprExpireTick(int durationMinutes)
        {
            if (durationMinutes <= 0)
            {
                return 0;
            }

            var durationMilliseconds = durationMinutes > int.MaxValue / 60000 ? int.MaxValue : durationMinutes * 60000;
            return HUtil32.GetTickCount() + durationMilliseconds;
        }
    }
}
