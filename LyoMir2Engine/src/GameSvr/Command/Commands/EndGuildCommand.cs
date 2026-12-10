using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 退出行会
    /// </summary>
    [GameCommand("EndGuild", "退出行会", 0)]
    public class EndGuildCommand : BaseCommond
    {
        [DefaultCommand]
        public void EndGuild(TPlayObject PlayObject)
        {
            if (PlayObject.m_MyGuild != null)
            {
                if (PlayObject.m_nGuildRankNo > 1)
                {
                    var guild = PlayObject.m_MyGuild;
                    if (guild.IsMember(PlayObject.m_sCharName)
                        && GuildExitScriptService.TryRemoveGuildMember(
                            PlayObject,
                            guild,
                            PlayObject.m_sCharName,
                            guildMasterRemove: false,
                            triggerBefore: true,
                            triggerAfter: true,
                            notifyServerGroup: true,
                            out _))
                    {
                        PlayObject.SysMsg("你已经退出行会。", MsgColor.Green, MsgType.Hint);
                    }
                }
                else
                {
                    PlayObject.SysMsg("行会掌门人不能这样退出行会!!!", MsgColor.Red, MsgType.Hint);
                }
            }
            else
            {
                PlayObject.SysMsg("你都没加入行会!!!", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
