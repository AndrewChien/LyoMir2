using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/gambling-shops")]
    public sealed class GamblingShops : IScriptModule
    {
        private const string CasinoNpcFileName = "Market_Def/赌博NPC/赌场-B013";
        private const string CasinoEntranceNpcFileName = "Market_Def/赌博NPC/赌庄-3";
        private const string BetChip = "筹码";
        private const string BetChipPack = "筹码包";
        private static readonly string[] DiceNames = { "一", "二", "三", "四", "五", "六" };

        public void Register(ScriptRegistry registry)
        {
            RegisterCasinoEntrance(registry.Npcs.For(CasinoEntranceNpcFileName));
            RegisterCasino(registry.Npcs.For(CasinoNpcFileName));
        }

        private static void RegisterCasinoEntrance(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "<[进入赌场]/@du100>",
                "官方提醒：大赌伤身 小赌怡情 请合理安排游戏时间 切勿沉迷赌博");
            RegisterTeleport(npc, "@du100", "B013", 11, 13);
        }

        private static void RegisterCasino(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临-天时地利人和-赌场-系统坐庄-童叟无欺");
                dialog.Say("※<开-始-下-注/@kaiz>※         ※<筹-码-兑-现/@chouma>※");
                dialog.Say("注：下注前请先在<商铺>兑换[筹码]！");
                dialog.Say("您当前的元宝为:" + context.Api.GetGameGold(player) + "个                           <返回土城/@huit>");
                return true;
            });

            RegisterTeleport(npc, "@huit", "3", 333, 333);
            MarketShopCommon.RegisterRawPage(npc, "@kaiz",
                "本赌庄有两种玩法供您选择：",
                "⑴│押大小│1 2 点为[小]│5 6 点为[大]│<赔率> 1：2│",
                "※<押1个筹码/@ya1>※  ※<押1个筹码包/@ya5>※  ※<押5个筹码包/@ya8>※",
                "───────────────────────────",
                "⑵│押点数│选择1-6点下注│<赔率> 1：5│",
                "※<押1个筹码/@1chou>※  ※<押1个筹码包/@5chou>※  ※<押5个筹码包/@10chou>※");
            RegisterBigSmallMenu(npc, "@ya1", "@ya11", "@ya12");
            RegisterBigSmallMenu(npc, "@ya5", "@ya51", "@ya52");
            RegisterBigSmallMenu(npc, "@ya8", "@ya81", "@ya82");

            RegisterBigSmallBet(npc, "@ya11", "@cube1", "@next_cube1", "大", BetChip, 1, BetChip, 2, 1);
            RegisterBigSmallBet(npc, "@ya12", "@cube2", "@next_cube2", "小", BetChip, 1, BetChip, 2, 1);
            RegisterBigSmallBet(npc, "@ya51", "@cube61", "@next_cube61", "大", BetChipPack, 1, BetChipPack, 2, 6);
            RegisterBigSmallBet(npc, "@ya52", "@cube52", "@next_cube52", "小", BetChipPack, 1, BetChipPack, 2, 6);
            RegisterBigSmallBet(npc, "@ya81", "@cube91", "@next_cube91", "大", BetChipPack, 5, BetChipPack, 10, 30);
            RegisterBigSmallBet(npc, "@ya82", "@cube82", "@next_cube82", "小", BetChipPack, 5, BetChipPack, 10, 30);

            RegisterPointMenu(npc, "@1chou", "@yima");
            RegisterPointMenu(npc, "@5chou", "@yiza");
            RegisterPointMenu(npc, "@10chou", "@yina");
            for (var point = 1; point <= 6; point++)
            {
                RegisterPointBet(npc, "@yima" + point, "@cubema" + point, point, BetChip, 1, BetChip, 5, 1, 4);
                RegisterPointBet(npc, "@yiza" + point, "@cubeza" + point, point, BetChipPack, 1, BetChipPack, 5, 6, 24);
                RegisterPointBet(npc, "@yina" + point, "@cubena" + point, point, BetChipPack, 5, BetChipPack, 25, 30, 120);
            }

            RegisterExchangePages(npc);
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterBigSmallMenu(NpcFileRegistry npc, string pageKey, string bigPageKey, string smallPageKey)
        {
            MarketShopCommon.RegisterRawPage(npc, pageKey,
                "　                        │",
                "　                        │",
                "　                        │",
                "　                        │",
                "　        ※<大/" + bigPageKey + ">※          │          ※<小/" + smallPageKey + ">※",
                "　                        │",
                "　                        │",
                "　                        │",
                "　                        │");
        }

        private static void RegisterPointMenu(NpcFileRegistry npc, string pageKey, string pagePrefix)
        {
            MarketShopCommon.RegisterRawPage(npc, pageKey,
                "　",
                "　",
                "　※<一/" + pagePrefix + "1>※              ※<二/" + pagePrefix + "2>※              ※<三/" + pagePrefix + "3>※",
                "　",
                "─────────────────────────",
                "　",
                "　※<四/" + pagePrefix + "4>※              ※<五/" + pagePrefix + "5>※              ※<六/" + pagePrefix + "6>※");
        }

        private static void RegisterBigSmallBet(
            NpcFileRegistry npc,
            string betPageKey,
            string resultPageKey,
            string legacyResultPageKey,
            string side,
            string stakeItem,
            int stakeCount,
            string prizeItem,
            int prizeCount,
            int stakeScore)
        {
            RegisterRollPage(npc, betPageKey, resultPageKey, stakeItem, stakeCount);
            npc.Page(resultPageKey, (context, player, call, dialog) =>
            {
                ShowDiceResult(context, player, call, dialog, Math.Clamp(context.Api.GetDValue(player, 0), 1, 6), legacyResultPageKey);
                return true;
            });
            npc.Page(legacyResultPageKey, (context, player, call, dialog) =>
            {
                var point = Math.Clamp(context.Api.GetDValue(player, 0), 1, 6);
                var won = IsBigSmallWin(side, point);
                ShowDiceResult(context, player, call, dialog, point, string.Empty);
                if (won)
                {
                    var message = "提示：[" + side + "]--恭喜赢得" + prizeCount + "个" + prizeItem;
                    context.Api.LocalMessage(player, message, MsgColor.Blue, MsgType.Say);
                    context.Api.NpcSay(player, call, "恭喜[" + player.m_sCharName + "]赢得【" + prizeCount + "个" + prizeItem + "】");
                    context.Api.GiveItem(player, prizeItem, prizeCount);
                    context.Api.IncrementGlobalInt("G11", stakeScore);
                }
                else
                {
                    context.Api.LocalMessage(player, "提示：[" + DescribePointForBigSmall(point) + "]--很遗憾！再接再厉哦！", MsgColor.Blue, MsgType.Say);
                    context.Api.IncrementGlobalInt("G12", stakeScore);
                }

                return true;
            });
        }

        private static void RegisterPointBet(
            NpcFileRegistry npc,
            string betPageKey,
            string resultPageKey,
            int selectedPoint,
            string stakeItem,
            int stakeCount,
            string prizeItem,
            int prizeCount,
            int loseScore,
            int winScore)
        {
            RegisterRollPage(npc, betPageKey, resultPageKey, stakeItem, stakeCount);
            npc.Page(resultPageKey, (context, player, call, dialog) =>
            {
                var point = Math.Clamp(context.Api.GetDValue(player, 0), 1, 6);
                ShowDiceResult(context, player, call, dialog, point);
                if (point == selectedPoint)
                {
                    var message = "提示：[" + point + "]--恭喜赢得" + prizeCount + "个" + prizeItem;
                    context.Api.LocalMessage(player, message, MsgColor.Blue, MsgType.Say);
                    context.Api.NpcSay(player, call, "恭喜[" + player.m_sCharName + "]赢得【" + prizeCount + "个" + prizeItem + "】");
                    context.Api.GiveItem(player, prizeItem, prizeCount);
                    context.Api.IncrementGlobalInt("G11", winScore);
                }
                else
                {
                    context.Api.LocalMessage(player, "提示：[" + point + "]--很遗憾！再接再厉哦！", MsgColor.Blue, MsgType.Say);
                    context.Api.IncrementGlobalInt("G12", loseScore);
                }

                return true;
            });
        }

        private static void RegisterRollPage(NpcFileRegistry npc, string betPageKey, string resultPageKey, string stakeItem, int stakeCount)
        {
            npc.Page(betPageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, stakeItem, stakeCount) || !context.Api.TakeItem(player, stakeItem, stakeCount))
                {
                    context.Api.MessageBox(player, "请打开商铺兑换[筹码]后再来！");
                    return true;
                }

                var point = context.Api.RandomDValue(player, 0, 1, 7);
                context.Api.RollYut(player, resultPageKey);
                dialog.Say("正在投骰子…………");
                return true;
            });
        }

        private static void ShowDiceResult(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog, int point, string nextPageKey = "")
        {
            dialog.Say("骰子的点数 ：" + point);
            dialog.Say("<继续玩GO GO GO/@KAIz>");
            dialog.Say("<不玩了/@exit>");
            if (!string.IsNullOrWhiteSpace(nextPageKey))
            {
                dialog.Goto(nextPageKey);
            }
        }

        private static void RegisterExchangePages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@chouma",
                "欢迎光临--天时地利人和-赌场",
                "您想兑现多少筹码呢？赌场将按照惯例抽一成",
                "※<筹码-兑现-元宝/@huan3>※",
                "※<筹码包-兑现-元宝/@huan4>※",
                "注：筹码包双击可转化为6个筹码                <返回/@main>");
            RegisterExchange(npc, "@huan3", BetChip, 1, 45);
            RegisterExchange(npc, "@huan4", BetChipPack, 1, 270);
        }

        private static void RegisterExchange(NpcFileRegistry npc, string pageKey, string itemName, int count, int gameGold)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, itemName, count) || !context.Api.TakeItem(player, itemName, count))
                {
                    context.Api.MessageBox(player, "您没有" + itemName + "，无法兑换！");
                    return true;
                }

                context.Api.GiveGameGold(player, gameGold);
                context.Api.LocalMessage(player, "提示：当前元宝数量：" + context.Api.GetGameGold(player), MsgColor.Green, MsgType.Say);
                return true;
            });
        }

        private static bool IsBigSmallWin(string side, int point)
        {
            return string.Equals(side, "大", StringComparison.Ordinal) ? point >= 5 : point <= 2;
        }

        private static string DescribePointForBigSmall(int point)
        {
            if (point <= 2)
            {
                return "小";
            }

            return point >= 5 ? "大" : point + "点";
        }

        private static void RegisterTeleport(NpcFileRegistry npc, string pageKey, string mapName, int x, int y)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, mapName, x, y);
                return true;
            });
        }
    }
}
