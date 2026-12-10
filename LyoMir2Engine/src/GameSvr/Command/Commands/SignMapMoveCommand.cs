using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 回到上次死亡地点
    /// </summary>
    [GameCommand("SignMapMove", "回到上次死亡地点", 10)]
    public class SignMapMoveCommand : BaseCommond
    {
        [DefaultCommand]
        public void SignMapMove(TPlayObject PlayObject)
        {
            if (PlayObject == null)
            {
                return;
            }

            if (!PlayObject.m_boSignMap || string.IsNullOrWhiteSpace(PlayObject.m_sSignMap))
            {
                PlayObject.SysMsg("未记录上次死亡地点。", MsgColor.Red, MsgType.Hint);
                return;
            }

            var envir = M2Share.MapManager.FindMap(PlayObject.m_sSignMap);
            if (envir == null)
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sTheMapNotFound, PlayObject.m_sSignMap), MsgColor.Red, MsgType.Hint);
                return;
            }

            if (PlayObject.m_btPermission < this.GameCommand.nPermissionMin && !M2Share.CanMoveMap(PlayObject.m_sSignMap))
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sTheMapDisableMove, PlayObject.m_sSignMap, envir.sMapDesc), MsgColor.Red, MsgType.Hint);
                return;
            }

            if (!envir.CanWalk(PlayObject.m_nSignMapX, PlayObject.m_nSignMapY, true))
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sGameCommandPositionMoveCanotMoveToMap, PlayObject.m_sSignMap, PlayObject.m_nSignMapX, PlayObject.m_nSignMapY), MsgColor.Green, MsgType.Hint);
                return;
            }

            PlayObject.SpaceMove(PlayObject.m_sSignMap, PlayObject.m_nSignMapX, PlayObject.m_nSignMapY, 0);
            PlayObject.m_boSignMap = false;
        }
    }
}
