using SystemModule;

namespace GameSvr;

public partial class TBaseObject
{
    internal byte BuffSchedulerGreenPoisoningPoint
    {
        get => m_btGreenPoisoningPoint;
        set => m_btGreenPoisoningPoint = value;
    }

    public void SetStatusTime(int statusIndex, ushort value, bool resetTick = true)
    {
        if ((uint)statusIndex >= (uint)m_wStatusTimeArr.Length) return;
        m_wStatusTimeArr[statusIndex] = value;
        int currentTick = HUtil32.GetTickCount();
        if (resetTick) m_dwStatusArrTick[statusIndex] = currentTick;
        BuffSchedulerBridge.NotifyStatusTimeChanged(this, statusIndex, currentTick);
    }

    public void SetTemporaryAbilityStatus(int statusIndex, ushort value, int timeoutTick)
    {
        if ((uint)statusIndex >= (uint)m_wStatusArrValue.Length) return;
        m_wStatusArrValue[statusIndex] = value;
        m_dwStatusArrTimeOutTick[statusIndex] = timeoutTick;
        BuffSchedulerBridge.NotifyAbilityStatusChanged(this, statusIndex, HUtil32.GetTickCount());
    }

    public void ResetBuffSchedulerTracking() => BuffSchedulerBridge.ResetActor(this);

    private void ProcessBuffStatuses()
    {
        int currentTick = HUtil32.GetTickCount();
        if (BuffSchedulerBridge.TryTakeAuthorityDue(this, currentTick, out uint dueMask))
        {
            ProcessAuthorityBuffDue(dueMask, currentTick);
            return;
        }

        BuffSchedulerBridge.PrepareLegacy(this, currentTick);
        ProcessLegacyTimedStatuses(currentTick);
        ProcessLegacyPoisonPulse(currentTick);
        BuffSchedulerBridge.CompleteShadow(this, currentTick);
    }

    private void ProcessAuthorityBuffDue(uint dueMask, int currentTick)
    {
        bool changed = false;
        bool needRecalc = false;
        try
        {
            for (var index = 0; index < CompactBuffSchedulerHost.StatusKindCount; index++)
            {
                if ((dueMask & (1u << index)) == 0) continue;
                ushort value = m_wStatusTimeArr[index];
                if (value == 0 || value >= 60000) continue;
                if (unchecked(currentTick - m_dwStatusArrTick[index]) <= 1000)
                {
                    BuffSchedulerBridge.RescheduleKind(this, index, currentTick);
                    continue;
                }
                m_wStatusTimeArr[index] = (ushort)(value - 1);
                m_dwStatusArrTick[index] += 1000;
                if (m_wStatusTimeArr[index] == 0)
                {
                    ApplyStatusExpiration(index, ref changed, ref needRecalc);
                }
                else
                {
                    BuffSchedulerBridge.RescheduleKind(this, index, currentTick);
                }
            }

            for (var index = 0; index < CompactBuffSchedulerHost.AbilityKindCount; index++)
            {
                int kind = CompactBuffSchedulerHost.AbilityKindOffset + index;
                if ((dueMask & (1u << kind)) == 0) continue;
                if (m_wStatusArrValue[index] == 0) continue;
                if (currentTick <= m_dwStatusArrTimeOutTick[index])
                {
                    BuffSchedulerBridge.RescheduleKind(this, kind, currentTick);
                    continue;
                }
                m_wStatusArrValue[index] = 0;
                needRecalc = true;
                SendTemporaryAbilityExpiredMessage(index);
            }

            ApplyStatusSideEffects(changed, needRecalc);
        }
        catch (Exception)
        {
            M2Share.ErrorMessage("[Exception] TBaseObject::Run 5");
        }

        if ((dueMask & (1u << CompactBuffSchedulerHost.PoisonPulseKind)) != 0)
        {
            try
            {
                int interval = Math.Max(1, M2Share.g_Config.dwPosionDecHealthTime);
                if (unchecked(currentTick - m_dwPoisoningTick) > interval)
                {
                    m_dwPoisoningTick = currentTick;
                    if (m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] > 0)
                    {
                        ApplyGreenPoisonDamage();
                        BuffSchedulerBridge.RescheduleKind(this, CompactBuffSchedulerHost.PoisonPulseKind, currentTick);
                    }
                }
                else
                {
                    BuffSchedulerBridge.RescheduleKind(this, CompactBuffSchedulerHost.PoisonPulseKind, currentTick);
                }
            }
            catch
            {
                M2Share.ErrorMessage("[Exception] TBaseObject::Run 6");
            }
        }
    }

    private void ProcessLegacyTimedStatuses(int currentTick)
    {
        try
        {
            bool changed = false;
            bool needRecalc = false;
            for (var index = m_dwStatusArrTick.GetLowerBound(0); index <= m_dwStatusArrTick.GetUpperBound(0); index++)
            {
                if ((m_wStatusTimeArr[index] > 0) && (m_wStatusTimeArr[index] < 60000) &&
                    unchecked(currentTick - m_dwStatusArrTick[index]) > 1000)
                {
                    m_wStatusTimeArr[index] -= 1;
                    m_dwStatusArrTick[index] += 1000;
                    if (m_wStatusTimeArr[index] == 0) ApplyStatusExpiration(index, ref changed, ref needRecalc);
                }
            }
            for (var index = m_wStatusArrValue.GetLowerBound(0); index <= m_wStatusArrValue.GetUpperBound(0); index++)
            {
                if (m_wStatusArrValue[index] > 0 && currentTick > m_dwStatusArrTimeOutTick[index])
                {
                    m_wStatusArrValue[index] = 0;
                    needRecalc = true;
                    SendTemporaryAbilityExpiredMessage(index);
                }
            }
            ApplyStatusSideEffects(changed, needRecalc);
        }
        catch (Exception)
        {
            M2Share.ErrorMessage("[Exception] TBaseObject::Run 5");
        }
    }

    private void ProcessLegacyPoisonPulse(int currentTick)
    {
        try
        {
            if (unchecked(currentTick - m_dwPoisoningTick) > M2Share.g_Config.dwPosionDecHealthTime)
            {
                m_dwPoisoningTick = currentTick;
                if (m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] > 0) ApplyGreenPoisonDamage();
            }
        }
        catch
        {
            M2Share.ErrorMessage("[Exception] TBaseObject::Run 6");
        }
    }

    private void ApplyStatusExpiration(int index, ref bool changed, ref bool needRecalc)
    {
        changed = true;
        switch (index)
        {
            case Grobal2.STATE_TRANSPARENT:
                m_boHideMode = false;
                break;
            case Grobal2.STATE_DEFENCEUP:
                needRecalc = true;
                SysMsg("Defense strength is back to normal.", MsgColor.Green, MsgType.Hint);
                break;
            case Grobal2.STATE_MAGDEFENCEUP:
                needRecalc = true;
                SysMsg("Magical defense strength is back to normal.", MsgColor.Green, MsgType.Hint);
                break;
            case Grobal2.STATE_BUBBLEDEFENCEUP:
                m_boAbilMagBubbleDefence = false;
                break;
        }
    }

    private void SendTemporaryAbilityExpiredMessage(int index)
    {
        string message = index switch
        {
            0 => "Removed temporarily increased destructive power.",
            1 => "Removed temporarily increased magic power.",
            2 => "Removed temporarily increased zen power.",
            3 => "Removed temporarily increased hitting speed.",
            4 => "Removed temporarily increased HP.",
            5 => "Removed temporarily increased MP.",
            _ => string.Empty
        };
        if (message.Length != 0) SysMsg(message, MsgColor.Green, MsgType.Hint);
    }

    private void ApplyStatusSideEffects(bool changed, bool needRecalc)
    {
        if (changed)
        {
            m_nCharStatus = GetCharStatus();
            StatusChanged();
        }
        if (needRecalc)
        {
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            HealthSpellChanged();
        }
    }

    private void ApplyGreenPoisonDamage()
    {
        if (m_boAnimal) m_nMeatQuality -= 1000;
        DamageHealth(m_btGreenPoisoningPoint + 1);
        m_nHealthTick = 0;
        m_nSpellTick = 0;
        HealthSpellChanged();
    }
}
