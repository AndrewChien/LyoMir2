using System;
using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private bool m_boScriptBodyColorActive;
        private bool m_boScriptBodyColorRenewCycle;
        private bool m_boScriptBodyColorRestoreOnExpire;
        private byte m_btScriptBodyColorOriginalHair;
        private byte m_btScriptBodyColorOriginalWear;
        private bool m_boScriptBodyColorOriginalHairRgbActive;
        private byte m_btScriptBodyColorOriginalHairRed;
        private byte m_btScriptBodyColorOriginalHairGreen;
        private byte m_btScriptBodyColorOriginalHairBlue;
        private int m_dwScriptBodyColorExpireTick;
        private int m_dwScriptBodyColorCycleTick;
        private int m_nScriptBodyColorCycleIndex;

        public void SetScriptBodyColor(byte color, int durationSeconds, bool renewCycle)
        {
            if (!m_boScriptBodyColorActive)
            {
                m_btScriptBodyColorOriginalHair = m_btHairColor;
                m_btScriptBodyColorOriginalWear = m_btWearColor;
                m_boScriptBodyColorOriginalHairRgbActive = m_boHairRgbColorActive;
                m_btScriptBodyColorOriginalHairRed = m_btHairColorRed;
                m_btScriptBodyColorOriginalHairGreen = m_btHairColorGreen;
                m_btScriptBodyColorOriginalHairBlue = m_btHairColorBlue;
            }

            m_boScriptBodyColorActive = durationSeconds > 0 || renewCycle;
            m_boScriptBodyColorRenewCycle = renewCycle;
            m_boScriptBodyColorRestoreOnExpire = durationSeconds > 0;
            m_dwScriptBodyColorExpireTick = durationSeconds > 0
                ? unchecked(HUtil32.GetTickCount() + durationSeconds * 1000)
                : 0;
            m_dwScriptBodyColorCycleTick = HUtil32.GetTickCount();
            m_nScriptBodyColorCycleIndex = 0;

            ApplyScriptBodyColor(renewCycle ? GetNextScriptBodyCycleColor(color) : color);

            if (!m_boScriptBodyColorActive)
            {
                m_boScriptBodyColorRestoreOnExpire = false;
                m_dwScriptBodyColorExpireTick = 0;
            }
        }

        public void ProcessScriptBodyColor()
        {
            if (!m_boScriptBodyColorActive)
            {
                return;
            }

            var now = HUtil32.GetTickCount();
            if (m_dwScriptBodyColorExpireTick > 0
                && unchecked(now - m_dwScriptBodyColorExpireTick) >= 0)
            {
                if (m_boScriptBodyColorRestoreOnExpire)
                {
                    if (m_boScriptBodyColorOriginalHairRgbActive)
                    {
                        SetHairRgbColor(
                            m_btScriptBodyColorOriginalHairRed,
                            m_btScriptBodyColorOriginalHairGreen,
                            m_btScriptBodyColorOriginalHairBlue);
                    }
                    else
                    {
                        SetHairPaletteColor(m_btScriptBodyColorOriginalHair);
                    }

                    m_btWearColor = m_btScriptBodyColorOriginalWear;
                    RefreshScriptBodyColorAppearance();
                }

                ClearScriptBodyColorState();
                return;
            }

            if (!m_boScriptBodyColorRenewCycle)
            {
                return;
            }

            var cycleInterval = Math.Max(1, M2Share.g_Config?.dwReNewNameColorTime ?? 2000);
            if (unchecked(now - m_dwScriptBodyColorCycleTick) < cycleInterval)
            {
                return;
            }

            m_dwScriptBodyColorCycleTick = now;
            ApplyScriptBodyColor(GetNextScriptBodyCycleColor(m_btWearColor));
        }

        private void ClearScriptBodyColorState()
        {
            m_boScriptBodyColorActive = false;
            m_boScriptBodyColorRenewCycle = false;
            m_boScriptBodyColorRestoreOnExpire = false;
            m_dwScriptBodyColorExpireTick = 0;
            m_dwScriptBodyColorCycleTick = 0;
            m_nScriptBodyColorCycleIndex = 0;
        }

        private void ApplyScriptBodyColor(byte color)
        {
            SetHairPaletteColor(color);
            m_btWearColor = color;
            RefreshScriptBodyColorAppearance();
        }

        private void RefreshScriptBodyColorAppearance()
        {
            FeatureChanged();
            if (m_btRaceServer != Grobal2.RC_PLAYOBJECT && m_btRaceServer != Grobal2.RC_PLAYCLONE)
            {
                SendRefMsg(
                    Grobal2.RM_APPEARANCECOLORCHANGED,
                    HUtil32.MakeWord(m_btHairColor, m_btWearColor),
                    GetFeatureToLong(),
                    0,
                    0,
                    BuildAppearanceColorMessage());
            }
        }

        private byte GetNextScriptBodyCycleColor(byte fallbackColor)
        {
            var colors = M2Share.g_Config?.ReNewNameColor;
            if (colors == null || colors.Length == 0)
            {
                return fallbackColor;
            }

            if (m_nScriptBodyColorCycleIndex < 0 || m_nScriptBodyColorCycleIndex >= colors.Length)
            {
                m_nScriptBodyColorCycleIndex = 0;
            }

            var color = colors[m_nScriptBodyColorCycleIndex++];
            if (m_nScriptBodyColorCycleIndex >= colors.Length)
            {
                m_nScriptBodyColorCycleIndex = 0;
            }

            return color;
        }
    }
}
