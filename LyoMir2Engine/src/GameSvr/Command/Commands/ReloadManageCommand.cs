using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("ReloadManage", "重新加载脚本", 10)]
    public class ReloadManageCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadManage(TPlayObject PlayObject)
        {
            if (M2Share.g_ManageNPC != null)
            {
                var accepted = M2Share.UserEngine.QueueLegacyScriptReload(
                    M2Share.g_ManageNPC,
                    PlayObject,
                    "登录脚本");
                PlayObject.SysMsg(
                    accepted ? "登录脚本重载已提交..." : "登录脚本重载队列已满...",
                    accepted ? MsgColor.Green : MsgColor.Red,
                    MsgType.Hint);
            }
            else
            {
                PlayObject.SysMsg("重新加载登录脚本失败...", MsgColor.Red, MsgType.Hint);
            }

            if (M2Share.g_FunctionNPC != null)
            {
                var accepted = M2Share.UserEngine.QueueLegacyScriptReload(
                    M2Share.g_FunctionNPC,
                    PlayObject,
                    "功能脚本");
                PlayObject.SysMsg(
                    accepted ? "功能脚本重载已提交..." : "功能脚本重载队列已满...",
                    accepted ? MsgColor.Green : MsgColor.Red,
                    MsgType.Hint);
            }
            else
            {
                PlayObject.SysMsg("重新加载功能脚本失败...", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
