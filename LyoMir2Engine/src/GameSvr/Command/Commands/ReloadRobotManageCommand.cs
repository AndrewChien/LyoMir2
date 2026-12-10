using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("ReloadRobotManage", "重新加载机器人管理列表", 10)]
    public class ReloadRobotManageCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadRobotManage(TPlayObject PlayObject)
        {
            if (M2Share.g_RobotNPC == null)
            {
                PlayObject.SysMsg("重新加载机器人专用脚本失败...", MsgColor.Red, MsgType.Hint);
                return;
            }

            var accepted = M2Share.UserEngine.QueueLegacyScriptReload(
                M2Share.g_RobotNPC,
                PlayObject,
                "机器人专用脚本");
            PlayObject.SysMsg(
                accepted ? "机器人专用脚本重载已提交..." : "机器人专用脚本重载队列已满...",
                accepted ? MsgColor.Green : MsgColor.Red,
                MsgType.Hint);
        }
    }
}
