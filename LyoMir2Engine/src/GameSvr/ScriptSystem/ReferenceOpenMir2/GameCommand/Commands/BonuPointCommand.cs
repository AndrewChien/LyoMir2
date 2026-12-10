using OpenMir2;
using SystemModule;
using SystemModule.Actors;
using SystemModule.Enums;

namespace CommandModule.Commands
{
    /// <summary>
    /// 调整指定玩家属性点
    /// </summary>
    [Command("BonuPoint", "调整指定玩家属性点", "人物名称 属性点数(不输入为查看点数)", 10)]
    public class BonuPointCommand : GameCommand
    {
        [ExecuteCommand]
        public void Execute(string[] @params, IPlayerActor PlayerActor)
        {
            if (@params == null)
            {
                return;
            }
            string sHumName = @params.Length > 0 ? @params[0] : "";
            int nCount = @params.Length > 1 ? HUtil32.StrToInt(@params[1], 0) : 0;
            if (string.IsNullOrEmpty(sHumName))
            {
                PlayerActor.SysMsg(Command.CommandHelp, MsgColor.Red, MsgType.Hint);
                return;
            }
            IPlayerActor mIPlayerActor = SystemShare.WorldEngine.GetPlayObject(sHumName);
            if (mIPlayerActor == null)
            {
                PlayerActor.SysMsg(string.Format(CommandHelp.NowNotOnLineOrOnOtherServer, sHumName), MsgColor.Red, MsgType.Hint);
                return;
            }
            if (nCount > 0)
            {
                mIPlayerActor.BonusPoint = nCount;
                mIPlayerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
                return;
            }
            var bonusAbil = mIPlayerActor.BonusAbil;
            int totalUsePoint = bonusAbil?.GetTotalUsePoint() ?? 0;
            string sMsg = string.Format(
                "未分配点数:{0} 已分配总点:{1} 已分配点数:(DC:{2} MC:{3} SC:{4} AC:{5} MAC:{6} HP:{7} MP:{8} HIT:{9} SPEED:{10} RESERVED:{11} ACLow:{12} ACHigh:{13} MACLow:{14} MACHigh:{15})",
                mIPlayerActor.BonusPoint,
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
                bonusAbil?.Reserved ?? 0,
                bonusAbil?.ACLow ?? 0,
                bonusAbil?.ACHigh ?? 0,
                bonusAbil?.MACLow ?? 0,
                bonusAbil?.MACHigh ?? 0);
            PlayerActor.SysMsg(string.Format("{0}的属性点数为:{1}", sHumName, sMsg), MsgColor.Red, MsgType.Hint);
        }
    }
}
