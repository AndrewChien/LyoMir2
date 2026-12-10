using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 调整指定玩家属性点
    /// </summary>
    [GameCommand("BonuPoint", "调整指定玩家属性点", "人物名称 属性点数(不输入为查看点数)", 10)]
    public class BonuPointCommand : BaseCommond
    {
        [DefaultCommand]
        public void BonuPoint(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sHumName = @Params.Length > 0 ? @Params[0] : "";
            var nCount = @Params.Length > 1 ? int.Parse(@Params[1]) : 0;
            string sMsg;
            if (string.IsNullOrEmpty(sHumName))
            {
                PlayObject.SysMsg(GameCommand.ShowHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            var m_PlayObject = M2Share.UserEngine.GetPlayObject(sHumName);
            if (m_PlayObject == null)
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sNowNotOnLineOrOnOtherServer, sHumName), MsgColor.Red, MsgType.Hint);
                return;
            }
            if (nCount > 0)
            {
                m_PlayObject.m_nBonusPoint = nCount;
                m_PlayObject.SendMsg(PlayObject, Grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, "");
                return;
            }
            var bonusAbil = m_PlayObject.m_BonusAbil;
            var totalUsePoint = bonusAbil?.GetTotalUsePoint() ?? 0;
            sMsg = string.Format(
                "未分配点数:{0} 已分配总点:{1} 已分配点数:(DC:{2} MC:{3} SC:{4} AC:{5} MAC:{6} HP:{7} MP:{8} HIT:{9} SPEED:{10} X2:{11} ACLow:{12} ACHigh:{13} MACLow:{14} MACHigh:{15})",
                m_PlayObject.m_nBonusPoint,
                totalUsePoint,
                bonusAbil?.DC ?? 0,
                bonusAbil?.MC ?? 0,
                bonusAbil?.SC ?? 0,
                bonusAbil?.AC ?? 0,
                bonusAbil?.MAC ?? 0,
                bonusAbil?.HP ?? 0,
                bonusAbil?.MP ?? 0,
                bonusAbil?.Hit ?? 0,
                bonusAbil?.Speed ?? 0,
                bonusAbil?.X2 ?? 0,
                bonusAbil?.ACLow ?? 0,
                bonusAbil?.ACHigh ?? 0,
                bonusAbil?.MACLow ?? 0,
                bonusAbil?.MACHigh ?? 0);
            PlayObject.SysMsg(string.Format("{0}的属性点数为:{1}", sHumName, sMsg), MsgColor.Red, MsgType.Hint);
        }
    }
}
