using GameSvr.Scripting;
using SystemModule;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/QFunctionPages")]
    public sealed class QFunctionPages : IScriptModule
    {
        private const string QFunctionNpc = "Market_Def/QFunction-0";
        private const string QFunctionNpcCopy = "Market_Def/QFunction-0 - 副本";

        public void Register(ScriptRegistry registry)
        {
            RegisterPages(registry.Npcs.For(QFunctionNpc));
            RegisterPages(registry.Npcs.For(QFunctionNpcCopy));
        }

        private static void RegisterPages(NpcFileRegistry npc)
        {
            RegisterUseItem1(npc);
            RegisterUseItem3(npc);
            RegisterUseItem4(npc);
            RegisterUseItem99(npc);
            RegisterPremiumPassPages(npc);
            RegisterFireworkPages(npc);
            RegisterOfflineRobotPages(npc);
            RegisterUserCommandPages(npc);
            RegisterMonsterKillPages(npc);
            RegisterClose(npc);
        }

        private static void RegisterUseItem1(NpcFileRegistry npc)
        {
            npc.Page("[@_UseItem(1)]", (context, player, call, dialog) =>
            {
                if (player != null && !context.Api.HasItem(player, "服务器测试书卷"))
                {
                    context.Api.GiveItem(player, "服务器测试书卷", 1);
                }

                dialog.Goto("@Main-1");
                return true;
            });

            npc.Page("@Main-1", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎您登录本服务器");
                dialog.Say("谢谢您参与测试");
                dialog.Say(" ");
                dialog.Say("<<游戏地图/@TownCaves>>");
                return true;
            });

            npc.Page("@TownCaves", (context, player, call, dialog) =>
            {
                dialog.Say("<<管理员地图/@MapOfGM>>");
                dialog.Say("<<比奇省/@GMBichon>>");
                dialog.Say("<<沃玛森林/@GMWoomyon>>");
                dialog.Say("<<石槽矿山/@GMUMM>>");
                dialog.Say("<<夔龙城/@GMCastle>>");
                dialog.Say("<<道馆/@GMTaoVillage>>");
                dialog.Say("<<毒蛇山谷/@GMSerpent>>");
                dialog.Say("<<盟重省/@GMMongchon>>");
                dialog.Say("<<潘夜岛/@GMPrajna>>");
                dialog.Say("<<远古比奇/@GMPastBichon>>");
                dialog.Say("<<南蛮/@GMNAMMAN>>");
                dialog.Say("<<雪白县/@GMWhitevillage>>");
                dialog.Say("<<昆仑城/@GMGonRyun>>");
                dialog.Say("<<毒妖县/@GMGoDogYoHyun>>");
                dialog.Say("<返回/@_UseItem(1)>");
                return true;
            });

            AddSayPage(npc, "@GMGoDogYoHyun", new[]
            {
                "<<毒妖县/@GMDogYoHyunGo>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMDogYoHyunGo", "DogYoHyun", 454, 283);

            AddSayPage(npc, "@GMGonRyun", new[]
            {
                "<<昆仑城/@GMGonRyunSZ>>",
                "<<毒妖林入口/@GMDogYoLymSZ>>",
                "<<昆仑谷东入口/@GMGonRyunV0ESZ>>",
                "<<昆仑谷南入口/@GMGonRyunV0SSZ>>",
                "<<三清秘密书库/@GMInDun_SD_SecR_1>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMInDun_SD_SecR_1", "InDun_SD_SecR_1", 30, 25);
            AddTeleportPage(npc, "@GMGonRyunSZ", "GonRyun", 265, 283);
            AddTeleportPage(npc, "@GMDogYoLymSZ", "GonRyun", 775, 33);
            AddTeleportPage(npc, "@GMGonRyunV0ESZ", "GonRyun", 768, 638);
            AddTeleportPage(npc, "@GMGonRyunV0SSZ", "GonRyun", 672, 771);

            AddSayPage(npc, "@GMWhitevillage", new[]
            {
                "<<雪白县/@GMWhitevillageSZ>>",
                "<<雪人洞窟入口/@GMSnowcaveSZ>>",
                "<<冰川入口/@GMIcelandSZ>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMWhitevillageSZ", "whitevillage", 297, 250);
            AddTeleportPage(npc, "@GMSnowcaveSZ", "whitevillage", 465, 39);
            AddTeleportPage(npc, "@GMIcelandSZ", "whitevillage", 54, 35);
            AddTeleportPage(npc, "@MapOfGM", "GM", 135, 94);

            AddSayPage(npc, "@GMNAMMAN", new[]
            {
                "<<南蛮/@GMNAMMANSZ>>",
                "<<古代遗迹/@GMNAMMAN2SZ>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMNAMMANSZ", "NAMMAN", 701, 122);
            AddTeleportPage(npc, "@GMNAMMAN2SZ", "NAMMAN", 760, 724);

            AddSayPage(npc, "@GMPastBichon", new[]
            {
                "<<远古比奇/@GMPastBichonSZ>>",
                "<<魔龙东入口/@PastBichonEast>>",
                "<<魔龙西入口/@PastBichonWest>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMPastBichonSZ", "6", 121, 154);
            AddTeleportPage(npc, "@PastBichonEast", "6", 467, 379);
            AddTeleportPage(npc, "@PastBichonWest", "6", 456, 71);

            AddSayPage(npc, "@GMBichon", new[]
            {
                "<<比奇城/@BichonSZ>>",
                "<<边界村/@BichonBJC>>",
                "<<半兽古墓入口/@BichonOmaCave>>",
                "<<封闭的僵尸洞入口/@BichonMines>>",
                "<<竞技场二层/@BichonContest>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@BichonContest", "0139");
            AddTeleportPage(npc, "@BichonBJC", "0", 289, 617);
            AddTeleportPage(npc, "@BichonSZ", "0", 333, 267);
            AddTeleportPage(npc, "@BichonOmaCave", "0", 142, 42);
            AddTeleportPage(npc, "@BichonMines", "0", 660, 219);

            AddSayPage(npc, "@GMWoomyon", new[]
            {
                "<<沃玛村庄/@WoomyonSZ>>",
                "<<虫洞入口/@WoomyonInsect>>",
                "<<沃玛寺庙入口/@WoomyonWoomaT>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@WoomyonSZ", "1", 315, 81);
            AddTeleportPage(npc, "@WoomyonInsect", "1", 210, 524);
            AddTeleportPage(npc, "@WoomyonWoomaT", "1", 87, 284);

            AddSayPage(npc, "@GMUMM", new[]
            {
                "<<石槽矿山/@GMUMMSZ>>",
                "<<石槽矿区/@GMSG001SZ>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@GMUMMSZ", "UMM", 120, 173);
            AddTeleportPage(npc, "@GMSG001SZ", "UMM", 43, 108);

            AddSayPage(npc, "@GMSerpent", new[]
            {
                "<<毒蛇村/@SerpentSZ>>",
                "<<毒蛇矿区入口/@SerpentMines>>",
                "<Back/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@SerpentSZ", "2", 503, 484);
            AddTeleportPage(npc, "@SerpentMines", "2", 561, 174);

            AddSayPage(npc, "@GMMongchon", new[]
            {
                "<<梦重城/@MWSafeZone>>",
                "<<蜈蚣洞穴入口/@MWBugCave>>",
                "<<石墓入口/@MWStoneTemple>>",
                "<<祖玛寺庙入口/@MWZumaTemple>>",
                "<<悲月山洞入口/@MWFoxCave>>",
                "<<红名村/@MWPenal>>",
                "<<沙巴克/@MWSabuk>>",
                "<<沙巴克秘密通道入口/@MWSabukSecret>>",
                "<<沙巴克异秘洞入口/@MWSwamp>>",
                "<<沙遗迹入口/@MWForgottenCity>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@MWSafeZone", "3", 328, 330);
            AddTeleportPage(npc, "@MWBugCave", "3", 144, 93);
            AddTeleportPage(npc, "@MWStoneTemple", "3", 303, 327);
            AddTeleportPage(npc, "@MWZumaTemple", "3", 859, 179);
            AddTeleportPage(npc, "@MWFoxCave", "3", 654, 762);
            AddTeleportPage(npc, "@MWPenal", "3", 849, 673);
            AddTeleportPage(npc, "@MWSabuk", "3", 637, 284);
            AddTeleportPage(npc, "@MWSabukSecret", "3", 660, 273);
            AddTeleportPage(npc, "@MWSwamp", "3", 645, 254);
            AddTeleportPage(npc, "@MWForgottenCity", "3", 411, 200);

            AddSayPage(npc, "@GMCastle", new[]
            {
                "<<夔龙城/@CastleGISZ>>",
                "<<黑龙洞穴入口/@BDD>>",
                "<<封闭的黑龙洞穴入口/@CastleIceTemp>>",
                "<<神穿鬼路入口/@CastleDragonSwamp>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@CastleGISZ", "4", 226, 207);
            AddTeleportPage(npc, "@BDD", "4", 60, 71);
            AddTeleportPage(npc, "@CastleIceTemp", "4", 139, 69);
            AddTeleportPage(npc, "@CastleDragonSwamp", "4", 45, 211);

            AddSayPage(npc, "@GMPrajna", new[]
            {
                "<<潘夜岛/@PrajnaSZ>>",
                "<<般若石窟入口/@PrajnaCave>>",
                "<<般若神殿入口/@PrajnaTemple>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@PrajnaSZ", "5", 141, 334);
            AddTeleportPage(npc, "@PrajnaCave", "5", 524, 615);
            AddTeleportPage(npc, "@PrajnaTemple", "5", 570, 425);

            AddSayPage(npc, "@GMTaoVillage", new[]
            {
                "<<道馆/@TaoSafeZone>>",
                "<<迷石矿山入口/@TaoMineralMines>>",
                "<<丛林迷宫入口/@TaoTreePath>>",
                "<<玄月林入口/@TaoDarkForest>>",
                "<<赤月峡谷东入口/@TaoRedValley>>",
                "<<月之谷入口/@TaoLunar>>",
                "<返回/@_UseItem(1)>"
            });
            AddTeleportPage(npc, "@TaoSafeZone", "11", 186, 315);
            AddTeleportPage(npc, "@TaoMineralMines", "11", 44, 319);
            AddTeleportPage(npc, "@TaoTreePath", "11", 358, 248);
            AddTeleportPage(npc, "@TaoDarkForest", "11", 180, 194);
            AddTeleportPage(npc, "@TaoRedValley", "12", 93, 17);
            AddTeleportPage(npc, "@TaoLunar", "12", 52, 54);
        }

        private static void RegisterUseItem3(NpcFileRegistry npc)
        {
            AddSayPage(npc, "[@_UseItem(3)]", new[]
            {
                "此卷轴为你提供一次城邦之间的传送",
                "你想去哪里? ",
                " ",
                "<<边界村/@BVV&T1/CornflowerBlue>>",
                "<<比奇城/@BWV&T1/CornflowerBlue>>",
                "<<毒蛇山谷/@SVV&T1/CornflowerBlue>>",
                "<<梦村土城/@MWV&T1/CornflowerBlue>>",
                "<<沃玛村/@FV&T1/CornflowerBlue>>",
                "<<石槽村/@SeoVV&T1/CornflowerBlue>>",
                "<<夔龙城/@CRCV&T1/CornflowerBlue>>",
                "<<道馆/@TVV&T1/CornflowerBlue>>",
                "<<潘夜岛/@PTV&T1/CornflowerBlue>> "
            });
            AddTeleportPage(npc, "@BVV&T1", "0", 289, 617);
            AddTeleportPage(npc, "@BWV&T1", "0", 333, 267);
            AddTeleportPage(npc, "@SVV&T1", "2", 502, 485);
            AddTeleportPage(npc, "@MWV&T1", "3", 334, 332);
            AddTeleportPage(npc, "@FV&T1", "1", 318, 84);
            AddTeleportPage(npc, "@SeoVV&T1", "UMM", 132, 173);
            AddTeleportPage(npc, "@CRCV&T1", "4", 227, 207);
            AddTeleportPage(npc, "@TVV&T1", "11", 187, 304);
            AddTeleportPage(npc, "@PTV&T1", "5", 142, 334);
        }

        private static void RegisterUseItem4(NpcFileRegistry npc)
        {
            AddSayPage(npc, "[@_UseItem(4)]", new[]
            {
                "此卷轴为你提供一次危险区域的传送",
                "你想去哪里? ",
                " ",
                "<<半兽古墓入口/@OC1/CornflowerBlue>>",
                "<<毒蛇矿区入口/@SDM1/CornflowerBlue>>",
                "<<蛇谷通道入口/@VC1/CornflowerBlue>>",
                "<<地牢一层入口/@BC1/CornflowerBlue>>",
                "<<石墓一层入口/@ST1/CornflowerBlue>>",
                "<<祖玛寺庙入口/@ZT1/CornflowerBlue>>",
                "<<昆虫洞穴入口/@IC1/CornflowerBlue>>",
                "<<沃玛寺庙入口/@WT1/CornflowerBlue>>",
                "<<道馆矿区入口/@MM1/CornflowerBlue>>",
                "<<丛林迷宫入口/@TP1/CornflowerBlue>>",
                "<<赤月峡谷入口/@RV1/CornflowerBlue>>",
                "<<黑龙巢穴入口/@BDD1/CornflowerBlue>>",
                "<<骨魔洞穴入口/@PSC1/CornflowerBlue>>",
                "<<般若神殿入口/@PT1/CornflowerBlue>>",
                "<<地狱深渊入口/@RC1/CornflowerBlue>>",
                "<<地狱道入口/@HC1/CornflowerBlue>>"
            });
            AddTeleportPage(npc, "@OC1", "0", 144, 40);
            AddTeleportPage(npc, "@SDM1", "2", 562, 175);
            AddTeleportPage(npc, "@VC1", "LABY04", 83, 84);
            AddTeleportPage(npc, "@BC1", "3", 144, 92);
            AddTeleportPage(npc, "@ST1", "D710", 28, 17);
            AddTeleportPage(npc, "@ZT1", "0157", 15, 19);
            AddTeleportPage(npc, "@FT1", "3", 654, 763);
            AddTeleportPage(npc, "@IC1", "1", 209, 523);
            AddTeleportPage(npc, "@WT1", "1", 87, 283);
            AddTeleportPage(npc, "@MM1", "11", 44, 318);
            AddTeleportPage(npc, "@TP1", "11", 354, 243);
            AddTeleportPage(npc, "@RV1", "12", 319, 129);
            AddTeleportPage(npc, "@DF1", "11", 180, 195);
            AddTeleportPage(npc, "@TM1", "UMM", 43, 107);
            AddTeleportPage(npc, "@BDD1", "4", 61, 70);
            AddTeleportPage(npc, "@DC1", "4", 47, 212);
            AddTeleportPage(npc, "@PSC1", "5", 523, 615);
            AddTeleportPage(npc, "@PT1", "5", 569, 425);
            AddTeleportPage(npc, "@RC1", "HELL00", 245, 246);
            AddTeleportPage(npc, "@HC1", "HELL00", 244, 148);
        }

        private static void RegisterUseItem99(NpcFileRegistry npc)
        {
            npc.Page("[@_UseItem(99)]", (context, player, call, dialog) =>
            {
                if (player != null && context.Api.ReviveHero(player))
                {
                    context.Api.Hint(player, "英雄已复活。");
                    dialog.Say("英雄已复活。");
                }
                else
                {
                    dialog.Say("未找到可复活的在线英雄或玩家型从属对象。");
                    dialog.Say("请先通过英雄召回或假人上线流程挂接当前运行态英雄。");
                }

                return true;
            });
        }

        private static void RegisterPremiumPassPages(NpcFileRegistry npc)
        {
            AddSayPage(npc, "[@_UseItem(530)]", new[]
            {
                "高级通行证功能暂未开放。",
                "请保留物品，等待后续活动开放。"
            });
            AddSayPage(npc, "[@_UseItem(536)]", new[]
            {
                "PremiumPass is not available on this server.",
                "Please keep the item for a future event."
            });
            AddSayPage(npc, "[@_UseItem(542)]", new[]
            {
                "PremiumPass is not available on this server.",
                "Please keep the item for a future event."
            });
        }

        private static void RegisterOfflineRobotPages(NpcFileRegistry npc)
        {
            npc.Page("@假人上线A", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.DieHooks.HandleOfflineRobotRevive(context, player);
                return true;
            });

            npc.Page("@复活继续", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.DieHooks.HandleOfflineRobotRandomMap(context, player);
                return true;
            });

            npc.Page("@假人技能", (context, player, call, dialog) =>
            {
                if (player != null && context.Api.CheckJob(player, "wizard"))
                {
                    context.Api.SetStatus(player, 11, 100);
                    context.Api.DelayDefaultNpcPageMilliseconds(player, 15000, "@假人技能");
                }

                return true;
            });
        }

        private static void RegisterFireworkPages(NpcFileRegistry npc)
        {
            RegisterFireworkStep(npc, "@礼炮1", new[] { 79, 80, 81 }, "@礼炮2");
            RegisterFireworkStep(npc, "@礼炮2", new[] { 80, 81, 82 }, "@礼炮3");
            RegisterFireworkStep(npc, "@礼炮3", new[] { 81, 82, 83 }, "@礼炮4");
            RegisterFireworkStep(npc, "@礼炮4", new[] { 82, 83, 78 }, "@礼炮5");
            RegisterFireworkStep(npc, "@礼炮5", new[] { 83, 78, 79 }, "@礼炮6");
            RegisterFireworkStep(npc, "@礼炮6", new[] { 78, 81, 83 }, string.Empty);
        }

        private static void RegisterFireworkStep(NpcFileRegistry npc, string pageKey, int[] effects, string nextPageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                for (var i = 0; i < effects.Length; i++)
                {
                    context.Api.PlayEffect(player, effects[i]);
                }

                if (string.IsNullOrWhiteSpace(nextPageKey))
                {
                    context.Api.ClearDelayGoto(player);
                    return true;
                }

                context.Api.DelayDefaultNpcPageMilliseconds(player, QFunctionNpc, 2000, nextPageKey);
                return true;
            });
        }

        private static void RegisterUserCommandPages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "请选择需要使用的功能：",
                "<领取充值元宝/@UserCmd1>    <查看PK和声望/@UserCmd2>",
                "<离线摆摊/@UserCmd3>        <全区喊话/@UserCmd4>",
                "<系统代练/@UserCmd5>        <关闭/@exit>");

            npc.Page("@UserCmd1", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.ClaimRechargeGameGold(context, player);
                return true;
            });

            npc.Page("@UserCmd2", (context, player, call, dialog) =>
            {
                dialog.Say("　");
                dialog.Say("您当前的PK值：" + (player?.m_nPkPoint ?? 0) + " 点");
                dialog.Say("您当前的声望：" + context.Api.GetCredit(player) + " 点");
                dialog.Say("<[1点声望消除100点PK值]/@洗红>");
                return true;
            });

            npc.Page("@UserCmd3", (context, player, call, dialog) =>
            {
                if (player == null || !context.Api.IsOnMap(player, "GA0"))
                {
                    dialog.Say("　");
                    dialog.Say("离线摆摊只可以在[庄园]使用");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("改变摆摊外观：<[外观类型一]/@一>  <[外观类型二]/@二>  <[外观类型三]/@三>");
                dialog.Say("<[开启离线功能]/@OffLinePlay>  1000金币/次");
                dialog.Say("注：<服务器重启、脱机人物清理都将导致离线摆摊终止>");
                dialog.Say("　　<如果摆摊涉嫌欺诈，官方有权没收全部元宝并封号>");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@UserCmd4",
                "　",
                "　                  <[输入喊话内容]/@@sendMsg>");

            npc.RequestInput("@@sendMsg", (context, player, call, input, dialog) =>
            {
                var message = (input ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(message))
                {
                    context.Api.MessageBox(player, "请输入喊话内容");
                    return true;
                }

                if (!context.Api.CheckGameGold(player, ">", 4) || context.Api.TakeGameGold(player, 5) != 5)
                {
                    context.Api.LocalMessage(player, "提示：喊话一次需要5元宝", MsgColor.Red, MsgType.Hint);
                    return true;
                }

                context.Api.GlobalMessage(player.m_sCharName + ": " + message, MsgColor.Red, MsgType.Cust);
                return true;
            });

            npc.Page("@UserCmd5", (context, player, call, dialog) =>
            {
                dialog.Goto("@系统代练");
                return true;
            });

            npc.Page("@UserCmd6", (context, player, call, dialog) =>
            {
                var message = GetPageMessage(call);
                if (string.IsNullOrWhiteSpace(message))
                {
                    dialog.Say("请输入需要传音的内容。");
                    dialog.Say("<返回/@main>");
                    return true;
                }

                if (!context.Api.CheckGameGold(player, ">", 5) || context.Api.TakeGameGold(player, 6) != 6)
                {
                    context.Api.LocalMessage(player, "提示：使用千里传音需要支付6元宝", MsgColor.Red, MsgType.Hint);
                    return true;
                }

                context.Api.ScriptSendMessage(player.m_sCharName + ":" + message, 0, 151, 235);
                return true;
            });

            npc.Page("@UserCmd7", (context, player, call, dialog) =>
            {
                var message = GetPageMessage(call);
                if (!context.Api.IsAdmin(player))
                {
                    context.Api.MessageBox(player, "权限不足，无法发送公告。");
                    return true;
                }

                if (string.IsNullOrWhiteSpace(message))
                {
                    dialog.Say("请输入公告内容。");
                    dialog.Say("<返回/@main>");
                    return true;
                }

                context.Api.SendScrollMessage(message, 251, 0);
                return true;
            });

            npc.Page("@UserCmd8", (context, player, call, dialog) =>
            {
                if (!context.Api.OpenBrowser(player, "http://www.aresm2.com/web.htm"))
                {
                    context.Api.MessageBox(player, "客户端内嵌网页打开失败，当前地址：http://www.aresm2.com/web.htm");
                }

                return true;
            });

            npc.Page("@UserCmd9", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 58) == 3)
                {
                    context.Api.LocalMessage(player, "提示：游戏异常，中断连接!!!", MsgColor.Red, MsgType.Hint);
                    context.Api.Kick(player);
                    return true;
                }

                context.Api.IncrementMValue(player, 58);
                context.Api.LocalMessage(player, "提示：游戏异常!!!", MsgColor.Red, MsgType.Hint);
                return true;
            });

            npc.Page("@洗红", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckCredit(player, ">", 0u))
                {
                    context.Api.LocalMessage(player, "提示：声望不足1点，无法消除PK值！", MsgColor.Red, MsgType.Hint);
                    return true;
                }

                if (context.Api.TakeCredit(player, 1u) == 1u)
                {
                    context.Api.ReducePKPoint(player, 100);
                    context.Api.LocalMessage(player, "提示：成功消除100点PK值！", MsgColor.Green, MsgType.Say);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                context.Api.LocalMessage(player, "提示：声望扣除失败，无法消除PK值！", MsgColor.Red, MsgType.Hint);
                return true;
            });

            npc.Page("@OffLinePlay", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.StartOfflineStall(context, player);
                return true;
            });

            npc.Page("@一", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.ApplyStallLook(context, player, 0);
                return true;
            });

            npc.Page("@二", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.ApplyStallLook(context, player, 1);
                return true;
            });

            npc.Page("@三", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.ApplyStallLook(context, player, 2);
                return true;
            });
        }

        private static string GetPageMessage(NpcPageCall call)
        {
            if (call == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(call.Input))
            {
                return call.Input.Trim();
            }

            return call.Args.Count > 0 ? string.Join(" ", call.Args).Trim() : string.Empty;
        }

        private static void RegisterMonsterKillPages(NpcFileRegistry npc)
        {
            // 旧死亡流程固定探测该标签；本服旧 QFunction 无内容，C# 显式空承接用于阻断 txt 回落诊断。
            npc.Page("@PlayKillMob", (context, player, call, dialog) =>
            {
                return true;
            });
        }

        private static void RegisterClose(NpcFileRegistry npc)
        {
            npc.Page("@exit", (context, player, call, dialog) =>
            {
                dialog.Close();
                return true;
            });
        }

        private static void AddSayPage(NpcFileRegistry npc, string pageKey, IReadOnlyList<string> lines)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                foreach (var line in lines)
                {
                    dialog.Say(line);
                }

                return true;
            });
        }

        private static void AddTeleportPage(NpcFileRegistry npc, string pageKey, string mapName, int x = 0, int y = 0)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, mapName, x, y);
                dialog.Close();
                return true;
            });
        }
    }
}
