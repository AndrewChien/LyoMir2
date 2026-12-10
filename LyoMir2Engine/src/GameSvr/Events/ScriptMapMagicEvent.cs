using SystemModule;

namespace GameSvr
{
    public sealed class ScriptMapMagicEvent : Event
    {
        private const int LimitByTime = 0;
        private const int LimitByCount = 1;
        private readonly int _range;
        private readonly int _magicType;
        private readonly int _limitMode;
        private int _remainingTriggerCount;
        private readonly IList<TBaseObject> _targets = new List<TBaseObject>();

        public ScriptMapMagicEvent(TBaseObject owner, Envirnoment envir, short x, short y, int range, int magicType, int power, int limitMode, int limitValue)
            : base(envir, x, y, Math.Clamp(magicType, byte.MinValue, byte.MaxValue), GetContinueTime(limitMode, limitValue), false)
        {
            m_OwnBaseObject = owner;
            m_nDamage = Math.Max(0, power);
            m_nEventParam = Math.Max(0, range);
            m_dwRunTick = 1000;
            _range = Math.Max(0, range);
            _magicType = Math.Max(0, magicType);
            _limitMode = limitMode;
            _remainingTriggerCount = limitMode == LimitByCount ? Math.Max(0, limitValue) : 0;
        }

        public override void Run()
        {
            if (m_OwnBaseObject == null || m_Envir == null)
            {
                m_boClosed = true;
                Close();
                return;
            }

            m_Envir.GetRangeBaseObject(m_nX, m_nY, _range, true, _targets);
            var triggered = false;
            for (var i = 0; i < _targets.Count; i++)
            {
                var target = _targets[i];
                if (target == null || target.m_boDeath || target.m_boGhost || !m_OwnBaseObject.IsProperTarget(target))
                {
                    continue;
                }

                target.SendRefMsg(Grobal2.RM_SPELL, _magicType, target.m_nCurrX, target.m_nCurrY, _magicType, "");
                target.SendRefMsg(Grobal2.RM_MAGICFIRE, 0, HUtil32.MakeWord(2, _magicType), HUtil32.MakeLong(target.m_nCurrX, target.m_nCurrY), target.ObjectId, "");
                target.SendMsg(m_OwnBaseObject, Grobal2.RM_MAGSTRUCK_MINE, 0, m_nDamage, 0, 0, "");
                triggered = true;
            }
            _targets.Clear();

            if (triggered && _limitMode == LimitByCount)
            {
                _remainingTriggerCount--;
                if (_remainingTriggerCount <= 0)
                {
                    m_boClosed = true;
                    Close();
                    return;
                }
            }

            base.Run();
        }

        private static int GetContinueTime(int limitMode, int limitValue)
        {
            if (limitMode == LimitByTime)
            {
                return Math.Max(1, Math.Min(limitValue, int.MaxValue / 1000)) * 1000;
            }

            return int.MaxValue;
        }
    }
}
