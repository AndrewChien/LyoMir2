using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("ShowDenyIPaddrLogon", "", 10)]
    public class ShowDenyIPaddrLogonCommand : BaseCommond
    {
        [DefaultCommand]
        public void ShowDenyIPaddrLogon(TPlayObject PlayObject)
        {
            try
            {
                if (M2Share.g_DenyIPAddrList == null || M2Share.g_DenyIPAddrList.Count <= 0)
                {
                    PlayObject.SysMsg("禁止登录IP列表为空。", MsgColor.Green, MsgType.Hint);
                    return;
                }
                for (var i = 0; i < M2Share.g_DenyIPAddrList.Count; i++)
                {
                    PlayObject.SysMsg(M2Share.g_DenyIPAddrList[i], MsgColor.Green, MsgType.Hint);
                }
            }
            finally
            {
            }
        }
    }
}
