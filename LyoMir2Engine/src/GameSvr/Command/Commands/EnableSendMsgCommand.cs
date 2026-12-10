using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 从禁言列表中删除指定玩家
    /// </summary>
    [GameCommand("EnableSendMsg", "从禁言列表中删除指定玩家", "人物名称", 10)]
    public class EnableSendMsgCommand : BaseCommond
    {
        [DefaultCommand]
        public void EnableSendMsg(string[] @params, TPlayObject PlayObject)
        {
            if (@params == null)
            {
                return;
            }
            var sHumanName = @params.Length > 0 ? @params[0] : "";
            if (string.IsNullOrEmpty(sHumanName))
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }

            if (M2Share.RemoveDisableSendMsgList(sHumanName))
            {
                var m_PlayObject = M2Share.UserEngine.GetPlayObject(sHumanName);
                if (m_PlayObject != null)
                {
                    m_PlayObject.m_boFilterSendMsg = false;
                }

                PlayObject.SysMsg(sHumanName + " 已从禁言列表中删除。", MsgColor.Green, MsgType.Hint);
                return;
            }

            PlayObject.SysMsg(sHumanName + " 没有被禁言!!!", MsgColor.Red, MsgType.Hint);
        }
    }
}
