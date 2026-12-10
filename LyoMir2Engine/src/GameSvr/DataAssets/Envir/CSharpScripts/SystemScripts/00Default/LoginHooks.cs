using GameSvr.Scripting;
using System;
using System.Text;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：MapQuest_def/QManage.txt 的 @Login，以及 QuestDiary/月卡/游戏登陆的登录链路。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/LoginHooks")]
    public sealed class LoginHooks : IScriptModule
    {
        private const int GmViewNpcFlagIndex = 952;
        private const string MonthCardRecord = "QuestDiary/月卡/月卡记录.txt";
        private const string MonthCardNameList = "QuestDiary/月卡/月卡名单.txt";
        private const string LoginLog = "QuestDiary/游戏登陆/GM登陆记录.txt";
        private static readonly Encoding LegacyEncoding = SystemModule.LegacyProtocolEncoding.Gb2312;

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerLogin(OnPlayerLogin);
        }

        private static ScriptHookResult OnPlayerLogin(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            HandleQManageLogin(context, player);
            HandleGmLoginFlag(context, player);

            return ScriptHookResult.Handled;
        }

        private static void HandleQManageLogin(ScriptContext context, TPlayObject player)
        {
            if (context.Api.GetLevel(player) > 0)
            {
                LoadTrainingVariables(context, player);
                OfflineRobotSupport.LoadGlobals(context);
            }

            HandleOfflineRobotMainLogin(context, player);
            HandleMonthCard(context, player);
            HandleLoginSettings(context, player);
        }

        private static void LoadTrainingVariables(ScriptContext context, TPlayObject player)
        {
            var remaining = context.Api.LoadValue(player, "QuestDiary/代练系统/代练数据.txt", player.m_sCharName, "时长", "0");
            var marker = context.Api.LoadValue(player, "QuestDiary/代练系统/代练数据.txt", player.m_sCharName, "标识", "0");

            if (int.TryParse(remaining, out var remainingMinutes))
            {
                context.Api.SetVar(player, "时长", remainingMinutes.ToString());
            }

            if (int.TryParse(marker, out var markerMinutes))
            {
                context.Api.SetVar(player, "标识", markerMinutes.ToString());
            }
        }

        private static void HandleOfflineRobotMainLogin(ScriptContext context, TPlayObject player)
        {
            if (!context.Api.NameListContains(OfflineRobotSupport.OfflineRobotNameList, player.m_sCharName))
            {
                return;
            }

            context.Api.Teleport(player, "jiaren", 0, 0);
            context.Api.SetAttackMode(player, 1);

            if (context.Api.GetGlobalInt("开一键加载", 0) == 1)
            {
                OfflineRobotSupport.StartOfflinePlay(context, player);
            }
        }

        private static void HandleMonthCard(ScriptContext context, TPlayObject player)
        {
            if (context.Api.GetLevel(player) <= 34)
            {
                return;
            }

            if (context.Api.CheckUserDate(player, MonthCardRecord, 30, out _, out var remainingDays))
            {
                context.Api.MessageBox(player, "你的月卡已过期，请到【杂货铺】购买月卡！");
                context.Api.Hint(player, "你的月卡已过期,100秒后连接中断...");
                context.Api.DelayDefaultNpcPageMilliseconds(player, "MapQuest_def/QManage", 100000, "@踢人");
                return;
            }

            if (context.Api.CheckNameList(player, MonthCardNameList))
            {
                context.Api.LocalMessage(player, "[" + player.m_sCharName + "]月卡剩余：" + remainingDays + "天", MsgColor.Green, MsgType.Hint);
                context.Api.LocalMessage(player, "[" + player.m_sCharName + "]元宝数量：" + context.Api.GetGameGold(player) + "个", MsgColor.Green, MsgType.Hint);
                return;
            }

            context.Api.MessageBox(player, "等级达到35级，请到【杂货铺】购买月卡！");
            context.Api.Hint(player, "请及时进行月卡充值,100秒后连接中断...");
            context.Api.DelayDefaultNpcPageMilliseconds(player, "MapQuest_def/QManage", 100000, "@踢人");
        }

        private static void HandleLoginSettings(ScriptContext context, TPlayObject player)
        {
            if (context.Api.IsAdmin(player))
            {
                context.Api.Teleport(player, "T2361", 0, 0);
                context.Api.SetAdminMode(player, true);
                context.Api.SetSuperManMode(player, true);
                context.Api.SetObserverMode(player, true);
                context.Api.AppendLineToTextFile(LoginLog, player.m_sIPLocal + "┃" + player.m_sIPaddr, LegacyEncoding);
                return;
            }

            if (!player.m_boNewHuman)
            {
                return;
            }

            context.Api.SetDisableSendMsg(player, true);
            context.Api.Hint(player, "新人上线自动禁言，11级恢复正常");
            context.Api.LocalMessage(player, "系统代练命令：@代练", MsgColor.Green, MsgType.Notice);
            context.Api.LocalMessage(player, "领取充值命令：@元宝", MsgColor.Green, MsgType.Notice);
            context.Api.LocalMessage(player, "全区喊话命令：@喊", MsgColor.Green, MsgType.Notice);
            context.Api.LocalMessage(player, "千里传音命令：@传", MsgColor.Green, MsgType.Notice);
            context.Api.LocalMessage(player, "万能网页命令：@web", MsgColor.Green, MsgType.Notice);
            context.Api.IncrementGlobalInt("G1", 1);
        }

        private static void HandleGmLoginFlag(ScriptContext context, TPlayObject player)
        {
            if (player.m_btPermission <= 0)
            {
                return;
            }

            if (context.Api.GetFlag(player, GmViewNpcFlagIndex, out var flag) && flag)
            {
                return;
            }

            context.Api.SetFlag(player, GmViewNpcFlagIndex, value: true);
        }
    }
}
