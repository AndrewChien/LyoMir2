using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("TestStatus", "", 10)]
    public class TestStatusCommand : BaseCommond
    {
        [DefaultCommand]
        public void TestStatus(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null || PlayObject == null)
            {
                return;
            }

            if (PlayObject.m_btPermission < 6)
            {
                return;
            }

            var statusCount = PlayObject.m_wStatusTimeArr?.Length ?? 0;
            if (@Params.Length < 2
                || !int.TryParse(@Params[0], out var nType)
                || !int.TryParse(@Params[1], out var nTime)
                || nType < 0
                || nType >= statusCount
                || nTime < 0
                || nTime > ushort.MaxValue)
            {
                PlayObject.SysMsg("命令格式: @TestStatus 类型(0.." + Math.Max(statusCount - 1, 0) + ") 时长(秒)", MsgColor.Red, MsgType.Hint);
                return;
            }

            PlayObject.SetStatusTime(nType, (ushort)nTime);
            if (PlayObject.m_dwStatusArrTick != null && nType < PlayObject.m_dwStatusArrTick.Length)
            {
                PlayObject.m_dwStatusArrTick[nType] = nTime > 0 ? HUtil32.GetTickCount() : 0;
            }

            PlayObject.m_nCharStatus = PlayObject.GetCharStatus();
            PlayObject.StatusChanged();
            PlayObject.SysMsg(string.Format("状态编号:{0} 时间长度: {1} 秒", nType, nTime), MsgColor.Green, MsgType.Hint);
        }
    }
}
