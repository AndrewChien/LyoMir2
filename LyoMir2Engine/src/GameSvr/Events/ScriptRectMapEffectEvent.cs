using SystemModule;

namespace GameSvr
{
    public sealed class ScriptRectMapEffectEvent : Event
    {
        private const int DefaultViewRange = 12;
        private readonly int _width;
        private readonly int _height;
        private readonly int _effectType;
        private readonly int _seconds;
        private readonly IList<TBaseObject> _viewers = new List<TBaseObject>();

        public ScriptRectMapEffectEvent(TBaseObject owner, Envirnoment envir, int left, int top, int width, int height, int effectType, int seconds)
            : base(envir, left, top, Math.Clamp(effectType, byte.MinValue, byte.MaxValue), GetContinueTime(seconds), false)
        {
            m_OwnBaseObject = owner;
            m_nEventParam = Math.Max(0, width);
            m_dwRunTick = 1000;
            _width = Math.Max(0, width);
            _height = Math.Max(0, height);
            _effectType = Math.Clamp(effectType, byte.MinValue, byte.MaxValue);
            _seconds = Math.Max(0, seconds);
        }

        public int Width => _width;

        public int Height => _height;

        public int EffectType => _effectType;

        public int Seconds => _seconds;

        public override void Run()
        {
            if (m_Envir == null || _width <= 0 || _height <= 0)
            {
                m_boClosed = true;
                Close();
                return;
            }

            for (var x = m_nX; x < m_nX + _width; x++)
            {
                for (var y = m_nY; y < m_nY + _height; y++)
                {
                    BroadcastCellEffect(x, y);
                }
            }

            base.Run();
        }

        private void BroadcastCellEffect(int x, int y)
        {
            CollectViewers(x, y);
            if (_viewers.Count == 0)
            {
                return;
            }

            var sender = GetSender();
            for (var i = 0; i < _viewers.Count; i++)
            {
                var viewer = _viewers[i];
                if (!CanReceiveEffect(viewer))
                {
                    continue;
                }

                var source = sender ?? viewer;
                viewer.SendMsg(source, Grobal2.RM_SPELL, _effectType, x, y, _effectType, string.Empty);
                viewer.SendMsg(source, Grobal2.RM_MAGICFIRE, 0, HUtil32.MakeWord(2, _effectType), HUtil32.MakeLong(x, y), 0, string.Empty);
            }

            _viewers.Clear();
        }

        private void CollectViewers(int x, int y)
        {
            _viewers.Clear();
            var range = GetViewRange();
            if (M2Share.UserEngine != null)
            {
                M2Share.UserEngine.GetMapRageHuman(m_Envir, x, y, range, _viewers);
            }
            else
            {
                m_Envir.GetRangeBaseObject(x, y, range, true, _viewers);
            }

            if (m_OwnBaseObject != null
                && m_OwnBaseObject.m_PEnvir == m_Envir
                && !m_OwnBaseObject.m_boDeath
                && !m_OwnBaseObject.m_boGhost
                && Math.Abs(m_OwnBaseObject.m_nCurrX - x) <= range
                && Math.Abs(m_OwnBaseObject.m_nCurrY - y) <= range
                && !_viewers.Contains(m_OwnBaseObject))
            {
                _viewers.Add(m_OwnBaseObject);
            }
        }

        private TBaseObject GetSender()
        {
            return m_OwnBaseObject != null && !m_OwnBaseObject.m_boDeath && !m_OwnBaseObject.m_boGhost
                ? m_OwnBaseObject
                : null;
        }

        private static bool CanReceiveEffect(TBaseObject viewer)
        {
            return viewer != null
                && !viewer.m_boDeath
                && !viewer.m_boGhost
                && (viewer.m_btRaceServer == Grobal2.RC_PLAYOBJECT || viewer.m_boWantRefMsg);
        }

        private static int GetViewRange()
        {
            return M2Share.g_Config != null && M2Share.g_Config.nSendRefMsgRange > 0
                ? M2Share.g_Config.nSendRefMsgRange
                : DefaultViewRange;
        }

        private static int GetContinueTime(int seconds)
        {
            if (seconds <= 0)
            {
                return int.MaxValue;
            }

            return Math.Min(seconds, int.MaxValue / 1000) * 1000;
        }
    }
}
