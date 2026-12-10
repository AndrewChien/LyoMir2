using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        public const int ScriptSpeedCount = 3;

        private const int ScriptSpeedMinValue = -10;
        private const int ScriptSpeedMaxValue = 10;
        private const int ScriptMoveSpeedIndex = 0;
        private const int ScriptAttackSpeedIndex = 1;
        private const int ScriptMagicSpeedIndex = 2;
        private const int DefaultScriptSpeedStepMilliseconds = 25;

        public int[] m_ScriptSpeedValues;
        public int[] m_ScriptSpeedTimes;

        public bool SetScriptSpeed(int speedType, int speedValue, int durationSeconds)
        {
            if (speedType < 1
                || speedType > ScriptSpeedCount
                || speedValue < ScriptSpeedMinValue
                || speedValue > ScriptSpeedMaxValue
                || durationSeconds < 0)
            {
                return false;
            }

            EnsureScriptSpeedArrays();
            var index = speedType - 1;
            m_ScriptSpeedValues[index] = speedValue;
            m_ScriptSpeedTimes[index] = speedValue == 0 ? 0 : GetScriptSpeedExpireTick(durationSeconds);
            ApplyScriptSpeedIntervals();
            if (m_nSoftVersionDateEx != 0 && m_PEnvir != null)
            {
                SendServerConfig();
            }
            return true;
        }

        public bool ClearExpiredScriptSpeeds()
        {
            if (m_ScriptSpeedValues == null
                || m_ScriptSpeedTimes == null
                || m_ScriptSpeedTimes.Length < m_ScriptSpeedValues.Length)
            {
                return false;
            }

            var nowTick = HUtil32.GetTickCount();
            var changed = false;
            for (var i = 0; i < m_ScriptSpeedValues.Length; i++)
            {
                if (m_ScriptSpeedValues[i] != 0
                    && m_ScriptSpeedTimes[i] > 0
                    && nowTick > m_ScriptSpeedTimes[i])
                {
                    m_ScriptSpeedValues[i] = 0;
                    m_ScriptSpeedTimes[i] = 0;
                    changed = true;
                }
            }

            if (changed)
            {
                ApplyScriptSpeedIntervals();
                if (m_nSoftVersionDateEx != 0 && m_PEnvir != null)
                {
                    SendServerConfig();
                }
            }

            return changed;
        }

        public int GetScriptSpeedValue(int speedType)
        {
            return speedType >= 1
                && speedType <= ScriptSpeedCount
                && m_ScriptSpeedValues != null
                && speedType - 1 < m_ScriptSpeedValues.Length
                ? m_ScriptSpeedValues[speedType - 1]
                : 0;
        }

        public int GetCurrentAttackSpeedValue()
        {
            return m_nHitSpeed + GetScriptSpeedValue(2);
        }

        private void EnsureScriptSpeedArrays()
        {
            if (m_ScriptSpeedValues == null || m_ScriptSpeedValues.Length < ScriptSpeedCount)
            {
                m_ScriptSpeedValues = new int[ScriptSpeedCount];
            }
            if (m_ScriptSpeedTimes == null || m_ScriptSpeedTimes.Length < ScriptSpeedCount)
            {
                m_ScriptSpeedTimes = new int[ScriptSpeedCount];
            }
        }

        private void ApplyScriptSpeedIntervals()
        {
            EnsureScriptSpeedArrays();

            var speedStep = GetScriptSpeedStepMilliseconds();
            var baseHitInterval = M2Share.g_Config?.dwHitIntervalTime ?? m_dwHitIntervalTime;
            var baseMagicInterval = M2Share.g_Config?.dwMagicHitIntervalTime ?? m_dwMagicHitIntervalTime;
            var oldMagicInterval = m_dwMagicHitIntervalTime > 0 ? m_dwMagicHitIntervalTime : baseMagicInterval;

            m_dwRunIntervalTime = CalculateScriptSpeedInterval(
                M2Share.g_Config?.dwRunIntervalTime ?? m_dwRunIntervalTime,
                m_ScriptSpeedValues[ScriptMoveSpeedIndex],
                speedStep);
            m_dwWalkIntervalTime = CalculateScriptSpeedInterval(
                M2Share.g_Config?.dwWalkIntervalTime ?? m_dwWalkIntervalTime,
                m_ScriptSpeedValues[ScriptMoveSpeedIndex],
                speedStep);
            m_dwHitIntervalTime = CalculateScriptSpeedInterval(
                baseHitInterval,
                m_ScriptSpeedValues[ScriptAttackSpeedIndex],
                speedStep);
            m_dwMagicHitIntervalTime = CalculateScriptSpeedInterval(
                baseMagicInterval,
                m_ScriptSpeedValues[ScriptMagicSpeedIndex],
                speedStep);

            if (m_dwMagicAttackInterval > 0)
            {
                var magicDelta = m_dwMagicHitIntervalTime - oldMagicInterval;
                m_dwMagicAttackInterval = Math.Max(0, m_dwMagicAttackInterval + magicDelta);
            }
        }

        private static int CalculateScriptSpeedInterval(int baseInterval, int speedValue, int speedStep)
        {
            var adjusted = (long)Math.Max(0, baseInterval) - speedValue * (long)speedStep;
            return (int)Math.Clamp(adjusted, 0, int.MaxValue);
        }

        private static int GetScriptSpeedStepMilliseconds()
        {
            var configuredStep = (int)(M2Share.g_Config?.ClientConf?.btItemSpeed ?? DefaultScriptSpeedStepMilliseconds);
            return Math.Max(1, configuredStep);
        }

        private static int GetScriptSpeedExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            var expireTick = HUtil32.GetTickCount() + durationSeconds * 1000L;
            return (int)Math.Clamp(expireTick, int.MinValue, int.MaxValue);
        }
    }
}
