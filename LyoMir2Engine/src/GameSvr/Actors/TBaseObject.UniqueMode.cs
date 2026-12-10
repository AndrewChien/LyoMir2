using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private void ApplyUniqueModeFlags(GoodItem stdItem)
        {
            if (stdItem == null || stdItem.UniqueMode == 0)
            {
                return;
            }

            if (stdItem.HasUniqueFlag(GoodItem.UniqueParalize))
            {
                m_boParalysis = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueTeleport))
            {
                m_boTeleport = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueClearRing))
            {
                SetStatusTime(Grobal2.STATE_TRANSPARENT, 6 * 10 * 1000, false);
                m_boHideMode = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueProtection))
            {
                m_boMagicShield = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueRevival))
            {
                m_boRevival = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueMuscle))
            {
                m_boMuscleRing = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueFlame))
            {
                m_boFlameRing = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueHealing))
            {
                m_boRecoveryRing = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueProbe))
            {
                m_boProbeNecklace = true;
            }
            if (stdItem.HasUniqueFlag(GoodItem.UniqueSkill))
            {
                m_boFastTrain = true;
            }
        }
    }
}
