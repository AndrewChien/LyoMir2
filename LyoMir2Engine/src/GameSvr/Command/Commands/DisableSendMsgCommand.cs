using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    [GameCommand("DisableSendMsg", "", "人物名称", 10)]
    public class DisableSendMsgCommand : BaseCommond
    {
        [DefaultCommand]
        public void DisableSendMsg(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sHumanName = @Params.Length > 0 ? @Params[0] : "";
            if (string.IsNullOrEmpty(sHumanName))
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            var m_PlayObject = M2Share.UserEngine.GetPlayObject(sHumanName);
            if (m_PlayObject != null)
            {
                m_PlayObject.m_boFilterSendMsg = true;
            }
            if (M2Share.AddDisableSendMsgList(sHumanName))
            {
                PlayObject.SysMsg(sHumanName + " 已加入禁言列表。", MsgColor.Green, MsgType.Hint);
            }
            else
            {
                PlayObject.SysMsg(sHumanName + " 加入禁言列表失败。", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
