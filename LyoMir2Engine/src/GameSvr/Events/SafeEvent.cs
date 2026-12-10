using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 安全区光环
    /// </summary>
    public class SafeEvent : Event
    {
        public SafeEvent(Envirnoment Envir, int nX, int nY, int nType) : base(Envir, nX, nY, nType, WorldTickSnapshotContext.BusinessTickCount, true)
        {

        }

        public override void Run()
        {
            m_dwOpenStartTick = WorldTickSnapshotContext.BusinessTickCount;
            base.Run();
        }
    }
}
