using SystemModule;

namespace GameSvr
{
    public sealed class ScriptZoneEvent : Event
    {
        public const byte HealZoneType = 101;
        public const byte DamageZoneType = 102;

        private readonly int _range;
        private readonly int _point;
        private readonly bool _heal;
        private readonly IList<TBaseObject> _targets = new List<TBaseObject>();

        public ScriptZoneEvent(TBaseObject owner, Envirnoment envir, short x, short y, int range, int seconds, int point, bool heal)
            : base(envir, x, y, heal ? HealZoneType : DamageZoneType, GetContinueTime(seconds), false)
        {
            m_OwnBaseObject = owner;
            m_nDamage = Math.Max(0, point);
            m_nEventParam = Math.Max(0, range);
            m_dwRunTick = 1000;
            _range = Math.Max(0, range);
            _point = Math.Max(0, point);
            _heal = heal;
        }

        public override void Run()
        {
            if (m_Envir == null || _point <= 0)
            {
                m_boClosed = true;
                Close();
                return;
            }

            m_Envir.GetRangeBaseObject(m_nX, m_nY, _range, true, _targets);
            for (var i = 0; i < _targets.Count; i++)
            {
                var target = _targets[i];
                if (target == null || target.m_boDeath || target.m_boGhost)
                {
                    continue;
                }

                if (_heal)
                {
                    HealTarget(target);
                    continue;
                }

                if (m_OwnBaseObject == null || !m_OwnBaseObject.IsProperTarget(target))
                {
                    continue;
                }

                target.SendMsg(m_OwnBaseObject, Grobal2.RM_MAGSTRUCK_MINE, 0, _point, 0, 0, string.Empty);
            }
            _targets.Clear();

            base.Run();
        }

        private void HealTarget(TBaseObject target)
        {
            if (target is not TPlayObject || target.m_WAbil == null)
            {
                return;
            }

            target.m_WAbil.HP = (ushort)Math.Min(target.m_WAbil.MaxHP, target.m_WAbil.HP + _point);
            target.HealthSpellChanged();
        }

        private static int GetContinueTime(int seconds)
        {
            return Math.Max(1, Math.Min(seconds, int.MaxValue / 1000)) * 1000;
        }
    }
}
