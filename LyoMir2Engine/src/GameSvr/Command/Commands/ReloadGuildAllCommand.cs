using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 重新读取所有行会
    /// </summary>
    [GameCommand("ReloadGuildAll", "重新读取所有行会", 10)]
    public class ReloadGuildAllCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadGuildAll(TPlayObject PlayObject)
        {
            if (M2Share.nServerIndex != 0)
            {
                PlayObject.SysMsg(M2Share.g_sGameCommandReloadGuildOnMasterserver, MsgColor.Red, MsgType.Hint);
                return;
            }

            M2Share.GuildManager.LoadGuildInfo();
            PlayObject.SysMsg("重新加载行会信息完成.", MsgColor.Green, MsgType.Hint);
        }
    }
}
