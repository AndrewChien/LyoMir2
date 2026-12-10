using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private TAbility m_ScriptMonsterOriginalAbility;
        private int m_nScriptMonsterOriginalWalkSpeed;
        private int m_nScriptMonsterOriginalNextHitTime;
        private int m_dwScriptMonsterAbilityExpireTick;

        public bool HasScriptMonsterAbilitySnapshot => m_ScriptMonsterOriginalAbility != null;

        public void EnsureScriptMonsterAbilitySnapshot()
        {
            if (m_ScriptMonsterOriginalAbility != null)
            {
                return;
            }

            m_ScriptMonsterOriginalAbility = CloneAbility(m_Abil);
            m_nScriptMonsterOriginalWalkSpeed = m_nWalkSpeed;
            m_nScriptMonsterOriginalNextHitTime = m_nNextHitTime;
        }

        public void SetScriptMonsterAbilityExpireSeconds(int seconds)
        {
            EnsureScriptMonsterAbilitySnapshot();
            m_dwScriptMonsterAbilityExpireTick = seconds > 0
                ? HUtil32.GetTickCount() + seconds * 1000
                : 0;
        }

        public bool ClearExpiredScriptMonsterAbility()
        {
            if (m_ScriptMonsterOriginalAbility == null
                || m_dwScriptMonsterAbilityExpireTick <= 0
                || HUtil32.GetTickCount() < m_dwScriptMonsterAbilityExpireTick)
            {
                return false;
            }

            RestoreScriptMonsterAbilitySnapshot();
            return true;
        }

        public bool RestoreScriptMonsterAbilitySnapshot()
        {
            if (m_ScriptMonsterOriginalAbility == null)
            {
                return false;
            }

            var oldHp = m_WAbil?.HP ?? 0;
            var oldMp = m_WAbil?.MP ?? 0;
            m_Abil = CloneAbility(m_ScriptMonsterOriginalAbility);
            m_nWalkSpeed = m_nScriptMonsterOriginalWalkSpeed;
            m_nNextHitTime = m_nScriptMonsterOriginalNextHitTime;
            m_ScriptMonsterOriginalAbility = null;
            m_dwScriptMonsterAbilityExpireTick = 0;

            RecalcAbilitys();
            m_WAbil.HP = (ushort)HUtil32._MIN(oldHp, m_WAbil.MaxHP);
            m_WAbil.MP = (ushort)HUtil32._MIN(oldMp, m_WAbil.MaxMP);
            SendRefMsg(Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            return true;
        }
    }
}
