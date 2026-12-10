using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    [ScriptModule("SystemScripts/00Default/UseItems/StdModeFuncItems", false)]
    public sealed class StdModeFuncItems : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            for (var aniCount = 11; aniCount <= 40; aniCount++)
            {
                var capturedAniCount = aniCount;
                registry.RegisterOnPlayerStdModeFunc(capturedAniCount, (context, player, userItem, stdItem) =>
                    HandleStdModeFunc(context, player, capturedAniCount));
            }
        }

        private static ScriptHookResult HandleStdModeFunc(ScriptContext context, TPlayObject player, int aniCount)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            switch (aniCount)
            {
                case 11:
                    return RechargeMonthlyCard(context, player);
                case 12:
                    context.Api.Teleport(player, "3", 330, 330);
                    return ScriptHookResult.Handled;
                case 13:
                    context.Api.Teleport(player, "0", 333, 268);
                    return ScriptHookResult.Handled;
                case 14:
                    return PlayFirework(context, player);
                case 15:
                    context.Api.MobFireBurn(player, context.Api.GetCurrentMap(player), context.Api.GetCurrentX(player), context.Api.GetCurrentY(player), 5, 600, 0);
                    context.Api.LocalMessage(player, "提示：爱情火焰放置成功,持续时间600秒", MsgColor.Green, MsgType.Say);
                    return ScriptHookResult.Handled;
                case 16:
                    context.Api.MobFireBurn(player, context.Api.GetCurrentMap(player), context.Api.GetCurrentX(player), context.Api.GetCurrentY(player), 4, 600, 0);
                    context.Api.LocalMessage(player, "提示：神圣之光放置成功,持续时间600秒", MsgColor.Green, MsgType.Say);
                    return ScriptHookResult.Handled;
                case 17:
                case 18:
                case 19:
                case 20:
                case 21:
                case 22:
                case 23:
                    context.Api.PlayEffect(player, 61 + aniCount);
                    return ScriptHookResult.Handled;
                case 24:
                    context.Api.GiveGold(player, RandomGoldBundle());
                    return ScriptHookResult.Handled;
                case 25:
                    context.Api.PlayEffect(player, 3);
                    context.Api.Kill(player, 0);
                    return ScriptHookResult.Handled;
                case 26:
                    context.Api.RepairAllItems(player);
                    return ScriptHookResult.Handled;
                case 27:
                    return BundleItem(context, player, "疗伤药", "疗伤药包", "提示：6个疗伤药捆一包");
                case 28:
                    return BundleItem(context, player, "万年雪霜", "雪霜包", "提示：6个万年雪霜捆一包");
                case 29:
                    return BundleItem(context, player, "强效太阳水", "强效太阳包", "提示：6个强效太阳水捆一包");
                case 30:
                    return RecallInSabukPalace(context, player);
                case 31:
                    return GiveGameGold(context, player, 1);
                case 32:
                    return GiveGameGold(context, player, 10);
                case 33:
                    return GiveGameGold(context, player, 50);
                case 34:
                    return GiveGameGold(context, player, 100);
                case 35:
                    return GiveGameGold(context, player, 500);
                case 36:
                    return GiveGameGold(context, player, 1000);
                case 37:
                    return GiveGameGold(context, player, 5000);
                case 38:
                    return GiveGameGold(context, player, 10000);
                case 39:
                    return ExchangeGoldBar(context, player);
                case 40:
                    context.Api.GiveItem(player, "金条", 5);
                    return ScriptHookResult.Handled;
                default:
                    return ScriptHookResult.Continue;
            }
        }

        private static ScriptHookResult RechargeMonthlyCard(ScriptContext context, TPlayObject player)
        {
            const string monthCardList = @"QuestDiary\月卡\月卡名单.txt";
            const string monthCardRecord = @"QuestDiary\月卡\月卡记录.txt";

            context.Api.DelNameList(player, monthCardList);
            context.Api.DelUserDate(player, monthCardRecord);
            context.Api.AddNameList(player, monthCardList);
            context.Api.AddUserDate(player, monthCardRecord);
            context.Api.LocalMessage(player, "月卡充值成功！", MsgColor.Green, MsgType.Say);
            context.Api.LocalMessage(player, "充值日期：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), MsgColor.Green, MsgType.Say);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult PlayFirework(ScriptContext context, TPlayObject player)
        {
            context.Api.PlayEffect(player, 78);
            context.Api.PlayEffect(player, 79);
            context.Api.PlayEffect(player, 80);
            context.Api.GlobalMessage(
                "[" + player.m_sCharName + "]在:" + context.Api.GetCurrentMap(player) + context.Api.GetCurrentX(player) + ":" + context.Api.GetCurrentY(player) + "处燃放礼炮，大家快去欣赏哦！",
                ChatType.Announcement);
            context.Api.DelayDefaultNpcPageMilliseconds(player, "Market_Def/QFunction-0", 2000, "@礼炮1");
            return ScriptHookResult.Handled;
        }

        private static uint RandomGoldBundle()
        {
            var random = GameSvr.M2Share.RandomNumber;
            var amount = random != null ? random.Random(5000) : new Random().Next(0, 5000);
            return (uint)(amount + 1000);
        }

        private static ScriptHookResult BundleItem(ScriptContext context, TPlayObject player, string sourceItem, string resultItem, string failMessage)
        {
            if (!context.Api.HasItem(player, sourceItem, 6))
            {
                context.Api.LocalMessage(player, failMessage, MsgColor.Green, MsgType.Say);
                return ScriptHookResult.Handled;
            }

            if (context.Api.TakeItem(player, sourceItem, 6))
            {
                context.Api.GiveItem(player, resultItem, 1);
            }

            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult RecallInSabukPalace(ScriptContext context, TPlayObject player)
        {
            if (!context.Api.IsOnMap(player, "0150"))
            {
                context.Api.LocalMessage(player, "提示：仅限沙巴克皇宫内使用！", MsgColor.Green, MsgType.Say);
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "0150", 0, 0);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult GiveGameGold(ScriptContext context, TPlayObject player, int amount)
        {
            context.Api.GiveGameGold(player, amount);
            context.Api.LocalMessage(player, "提示:元宝增加" + amount + "个.您当前的元宝为：" + context.Api.GetGameGold(player) + "个", MsgColor.Green, MsgType.Say);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult ExchangeGoldBar(ScriptContext context, TPlayObject player)
        {
            if (context.Api.CheckGold(player, ">=", 19000001))
            {
                context.Api.GiveItem(player, "金条", 1);
                context.Api.MessageBox(player, "你身上携带的金钱太多了.无法再进行兑换!");
                return ScriptHookResult.Handled;
            }

            context.Api.GiveGold(player, 1000000);
            context.Api.LocalMessage(player, "提示：金币已经增加100W在包裹里面.", MsgColor.Green, MsgType.Say);
            return ScriptHookResult.Handled;
        }
    }
}
