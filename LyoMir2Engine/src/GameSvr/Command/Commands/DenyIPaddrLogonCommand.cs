using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 添加IP地址到禁止登录列表
    /// </summary>
    [GameCommand("DenyIPaddrLogon", "添加IP地址到禁止登录列表", "IP地址 是否永久封(0,1)", 10)]
    public class DenyIPaddrLogonCommand : BaseCommond
    {
        [DefaultCommand]
        public void DenyIPaddrLogon(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sIPaddr = @Params.Length > 0 ? @Params[0] : "";
            var sFixDeny = @Params.Length > 1 ? @Params[1] : "";
            if (sIPaddr == "")
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            try
            {
                if (sFixDeny != "" && sFixDeny[0] == '1')
                {
                    if (M2Share.AddDenyIPAddrList(sIPaddr, persistent: true))
                    {
                        PlayObject.SysMsg(sIPaddr + "已加入禁止登录IP列表", MsgColor.Green, MsgType.Hint);
                    }
                    else
                    {
                        PlayObject.SysMsg(sIPaddr + "加入禁止登录IP列表失败", MsgColor.Red, MsgType.Hint);
                    }
                }
                else
                {
                    if (M2Share.AddDenyIPAddrList(sIPaddr, persistent: false))
                    {
                        PlayObject.SysMsg(sIPaddr + "已加入临时禁止登录IP列表", MsgColor.Green, MsgType.Hint);
                    }
                    else
                    {
                        PlayObject.SysMsg(sIPaddr + "加入临时禁止登录IP列表失败", MsgColor.Red, MsgType.Hint);
                    }
                }
            }
            finally
            {
            }
        }
    }
}
