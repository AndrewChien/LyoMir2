using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("DenyAccountLogon", "", "登录帐号 是否永久封(0,1)", 10)]
    public class DenyAccountLogonCommand : BaseCommond
    {
        [DefaultCommand]
        public void DenyAccountLogon(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sAccount = @Params.Length > 0 ? @Params[0] : "";
            var sFixDeny = @Params.Length > 1 ? @Params[1] : "";
            if (sAccount == "")
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            try
            {
                if (sFixDeny != "" && sFixDeny[0] == '1')
                {
                    if (M2Share.AddDenyAccountList(sAccount, persistent: true))
                    {
                        PlayObject.SysMsg(sAccount + "已加入禁止登录帐号列表", MsgColor.Green, MsgType.Hint);
                    }
                    else
                    {
                        PlayObject.SysMsg(sAccount + "加入禁止登录帐号列表失败", MsgColor.Red, MsgType.Hint);
                    }
                }
                else
                {
                    if (M2Share.AddDenyAccountList(sAccount, persistent: false))
                    {
                        PlayObject.SysMsg(sAccount + "已加入临时禁止登录帐号列表", MsgColor.Green, MsgType.Hint);
                    }
                    else
                    {
                        PlayObject.SysMsg(sAccount + "加入临时禁止登录帐号列表失败", MsgColor.Red, MsgType.Hint);
                    }
                }
            }
            finally
            {
            }
        }
    }
}
