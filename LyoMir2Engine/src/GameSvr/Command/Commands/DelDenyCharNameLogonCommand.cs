using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("DelDenyCharNameLogon", "", "人物名称", 10)]
    public class DelDenyCharNameLogonCommand : BaseCommond
    {
        [DefaultCommand]
        public void DelDenyCharNameLogon(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sCharName = @Params.Length > 0 ? @Params[0] : "";
            if (sCharName == "")
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            var boDelete = false;
            try
            {
                if (M2Share.RemoveDenyChrNameList(sCharName))
                {
                    PlayObject.SysMsg(sCharName + "已从禁止登录人物列表中删除。", MsgColor.Green, MsgType.Hint);
                    boDelete = true;
                }
            }
            finally
            {
            }
            if (!boDelete)
            {
                PlayObject.SysMsg(sCharName + "没有被禁止登录。", MsgColor.Green, MsgType.Hint);
            }
        }
    }
}
