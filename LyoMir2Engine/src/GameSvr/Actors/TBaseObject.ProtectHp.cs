using System;
using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        public bool m_boScriptProtectHpEnabled;
        public int m_nScriptProtectHpCheck;
        public int m_nScriptProtectHpReserve;
        public bool m_boScriptProtectHpPercent;
        public int m_dwScriptProtectHpExpireTick;

        public void SetScriptProtectHp(int checkHp, int reserveHp, int durationSeconds, bool percent)
        {
            if (durationSeconds <= 0)
            {
                ClearScriptProtectHp();
                return;
            }

            m_boScriptProtectHpEnabled = true;
            m_nScriptProtectHpCheck = Math.Max(0, checkHp);
            m_nScriptProtectHpReserve = Math.Max(0, reserveHp);
            m_boScriptProtectHpPercent = percent;

            var durationMilliseconds = durationSeconds > int.MaxValue / 1000
                ? int.MaxValue
                : durationSeconds * 1000;
            m_dwScriptProtectHpExpireTick = unchecked(HUtil32.GetTickCount() + durationMilliseconds);
        }

        public void ClearScriptProtectHp()
        {
            m_boScriptProtectHpEnabled = false;
            m_nScriptProtectHpCheck = 0;
            m_nScriptProtectHpReserve = 0;
            m_boScriptProtectHpPercent = false;
            m_dwScriptProtectHpExpireTick = 0;
        }

        public bool TryApplyScriptProtectHp(int damage)
        {
            if (damage <= 0 || !m_boScriptProtectHpEnabled || m_WAbil == null)
            {
                return false;
            }

            if (IsScriptProtectHpExpired())
            {
                ClearScriptProtectHp();
                return false;
            }

            var currentHp = m_WAbil.HP;
            if (currentHp <= 0 || m_WAbil.MaxHP <= 0)
            {
                return false;
            }

            var checkHp = ResolveScriptProtectHpValue(m_nScriptProtectHpCheck, false);
            if (currentHp < checkHp || currentHp > damage)
            {
                return false;
            }

            var reserveHp = ResolveScriptProtectHpValue(m_nScriptProtectHpReserve, true);
            if (reserveHp <= 0)
            {
                reserveHp = 1;
            }

            reserveHp = Math.Min(reserveHp, m_WAbil.MaxHP);
            reserveHp = Math.Min(reserveHp, currentHp);
            m_WAbil.HP = (ushort)reserveHp;
            TriggerScriptProtectHpLabel();
            return true;
        }

        private bool IsScriptProtectHpExpired()
        {
            return m_dwScriptProtectHpExpireTick > 0
                && unchecked(HUtil32.GetTickCount() - m_dwScriptProtectHpExpireTick) >= 0;
        }

        private int ResolveScriptProtectHpValue(int value, bool capAtMaxHp)
        {
            if (!m_boScriptProtectHpPercent)
            {
                return capAtMaxHp ? Math.Min(value, m_WAbil.MaxHP) : value;
            }

            var clampedPercent = Math.Min(100, Math.Max(0, value));
            return (int)((long)m_WAbil.MaxHP * clampedPercent / 100);
        }

        private void TriggerScriptProtectHpLabel()
        {
            if (this is TPlayObject playObject && M2Share.g_FunctionNPC != null)
            {
                M2Share.g_FunctionNPC.GotoLable(playObject, "@ProtectHP", false);
            }
        }
    }
}
