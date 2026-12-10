using GameSvr.Scripting;
using SystemModule;

namespace LyoMir2.CSharpScripts.NPCs.NpcDef
{
    /// <summary>
    /// 对齐 Envir/Npc_Def 下已确认可闭环迁移的普通 NPC 页面。
    /// </summary>
    public sealed class NpcDefPages : INpcScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterOldMan(registry.Npcs.For("Npc_def/老人-3"));
            RegisterBiQiKing(registry.Npcs.For("Npc_def/比奇国王-0122"));
            RegisterSabukCastleManager(registry.Npcs.For("Npc_def/沙巴克城堡管理-0150"));
        }

        private static void RegisterOldMan(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("　");
                dialog.Say("<[查询最近攻城时间]/@aboutwar>");
                dialog.Say("<[查看沙城占领状态]/@WarStatus>");
                dialog.Say("<离 开/@exit>");
                return true;
            });

            npc.Page("@aboutwar", (context, player, call, dialog) =>
            {
                dialog.Say("下一次战役记录在:");
                dialog.Say("<$CASTLEWARDATE> , 20:00开始。");
                dialog.Say("<详细情况./@listwar>");
                return true;
            });

            npc.Page("@listwar", (context, player, call, dialog) =>
            {
                dialog.Say("<$LISTOFWAR>");
                dialog.Say("<返回/@aboutwar>");
                return true;
            });

            npc.Page("@WarStatus", (context, player, call, dialog) =>
            {
                dialog.Say("占领行会:<$OWNERGUILD>");
                dialog.Say("占领日期:<$CASTLECHANGEDATE>");
                dialog.Say("占领天数:<$CASTLEGETDAYS>");
                dialog.Say("行会掌门:<$LORD>");
                dialog.Say("当前时间:<$DATETIME>");
                return true;
            });

            RegisterExit(npc);
        }

        private static void RegisterBiQiKing(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("我是比齐皇宫管理人,掌管着许多事物。希望我能对你有帮助");
                dialog.Say("　");
                dialog.Say("<请求创建行会./@@buildguildnow>");
                dialog.Say("<申请行会战争./@guildwar>");
                dialog.Say("<如何建立行会./@buildguildexp>");
                dialog.Say("<有关行会战争./@guildwarexp>");
                dialog.Say("<申请攻城战争./@requestcastlewarA>");
                if (context.Api.HasItem(player, "祈福项链", 1))
                {
                    dialog.Say("<进献[祈福项链]/@rw01>");
                    dialog.Say("<探询[祈福项链]的秘密/@rw02>");
                }

                return true;
            });

            npc.Page("@buildguildnowA", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "创建行会开放时间：\\　\\10月21日晚8点");
                return true;
            });

            npc.Page("@requestcastlewarAA", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "尚未开放\\　\\具体攻城日期请关注系统公告");
                return true;
            });

            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                dialog.Say("　");
                dialog.Say("<祈福项链>真实属性：<COLOR=clFuchsia 幸运5 魔法躲避50% 攻击0-5 魔法0-5 道术0-5>");
                dialog.Say("是上古时期用做祈福的法器，由于制作工艺失传已久，属性归零");
                dialog.Say("我可以使用<COLOR=clFuchsia 祝福油>可以恢复项链的本来属性，但不敢保证100%成功");
                dialog.Say("　");
                dialog.Say("<复原[祈福项链]/@rw03>");
                dialog.Say("<进献[祈福项链]/@rw01>");
                return true;
            });

            npc.Page("@rw03", RestorePrayerNecklace);
            npc.Page("@QF", RestorePrayerNecklace);
            npc.Page("@@buildguildnow", (context, player, call, dialog) =>
            {
                context.Api.RequestBuildGuild(player, call.Input);
                return true;
            });

            npc.Page("@@guildwar", (context, player, call, dialog) =>
            {
                context.Api.RequestGuildWar(player, call.Input);
                return true;
            });

            npc.Page("@requestcastlewarnow", (context, player, call, dialog) =>
            {
                if (context.Api.ScheduleConquest(player, 0))
                {
                    dialog.Goto("~@request_ok");
                }

                return true;
            });

            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "祈福项链", 1))
                {
                    context.Api.MessageBox(player, "你没有祈福项链。");
                    return true;
                }

                if (!context.Api.TakeItem(player, "祈福项链", 1))
                {
                    context.Api.MessageBox(player, "进献祈福项链失败，请稍后再试。");
                    return true;
                }

                context.Api.GiveGold(player, 10000);
                context.Api.CloseNpcDialog(player, call);
                context.Api.MessageBox(player, "比奇人民感谢你！");
                return true;
            });

            npc.Page("@buildguildexp", (context, player, call, dialog) =>
            {
                dialog.Say("建立行会你应该证明你有资格。必须支付100万金币作为基础");
                dialog.Say("而且要取得位于沃玛寺庙底部深处的沃玛教主所拥有的号角!");
                dialog.Say("　");
                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@guildwar", (context, player, call, dialog) =>
            {
                dialog.Say("填写与你交战的敌对行会的名字，申请行会战争必须支付3万金币");
                dialog.Say("　");
                dialog.Say("<立即申请行会战争/@@guildwar>");
                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@guildwarexp", (context, player, call, dialog) =>
            {
                dialog.Say("<行会战/@guildwar2>是一种合法的战争，因为目前有许多行会和");
                dialog.Say("玩家都同意，这是<合法的/@warrule>的行会间战争。");
                dialog.Say("你是否<请求/@propose>行会战争?战争将");
                dialog.Say("进行3小时,你必须支付<$GUILDWARFEE>所规定的申请费用.");
                dialog.Say("　");
                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@guildwar2", (context, player, call, dialog) =>
            {
                dialog.Say("当你请求行会战争的时候,相同行会成员的名字将会出现在蓝色的。");
                dialog.Say(" 在另一方面,敌人的行会成员名字将会变成橘色的.开战中的行会");
                dialog.Say("成员在此期间登录,信息窗口会有[××在与你行会进行行会战]");
                dialog.Say("的信息出现，在这个时候，如果你杀敌了人的行会某一个成员,");
                dialog.Say("系统对你的行为将不会被视为 PK 。");
                dialog.Say("　");
                dialog.Say("<返回/@guildwarexp>");
                return true;
            });

            npc.Page("@warrule", (context, player, call, dialog) =>
            {
                dialog.Say("行会战争在城市中不能发生,它在城市某范围外或内部竞赛区");
                dialog.Say("域(一些建筑物之内)被启动.否则你 PK 你的身份将会是红色");
                dialog.Say("的!甚至在战争期间。");
                dialog.Say("　");
                dialog.Say("<返回/@guildwarexp>");
                return true;
            });

            npc.Page("@propose", (context, player, call, dialog) =>
            {
                dialog.Say("行会战争的提议只能由行会首领提出。");
                dialog.Say("　");
                dialog.Say("<返回/@guildwarexp>");
                return true;
            });

            npc.Page("@requestcastlewarA", (context, player, call, dialog) =>
            {
                dialog.Say("　");
                dialog.Say("为防止恶意申请攻城，递交祖玛头像需要先缴纳一根<金条>");
                dialog.Say("　");
                dialog.Say("<缴纳金条/@requestcastlewar>");
                dialog.Say("<关闭/@exit>");
                return true;
            });

            npc.Page("@requestcastlewar", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "金条", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "请先缴纳一根金条");
                    return true;
                }

                context.Api.TakeItem(player, "金条", 1);
                dialog.Say("请求对 沙巴克 作战你应该有祖玛教主的<头像>!");
                dialog.Say("战争将会在申请日期的第 二 天内开始。");
                dialog.Say("　");
                dialog.Say("<给祖玛头像/@requestcastlewarnow>");
                dialog.Say("<返回./@main>");
                return true;
            });

            npc.Page("~@request_ok", (context, player, call, dialog) =>
            {
                dialog.Say("你的请求被许可, <$CASTLEWARDATE> 战争将会发生在这个值得回忆");
                dialog.Say("的日子...剩下的时间不多了，祝你好运!");
                dialog.Say("　");
                dialog.Say("<关闭./@exit>");
                return true;
            });

            RegisterExit(npc);
        }

        private static void RegisterSabukCastleManager(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("沙巴克是在 <$OWNERGUILD> 的管理下。受约束于 <$LORD>");
                dialog.Say("城堡总黄金是: <$CASTLEGOLD>");
                dialog.Say("今天的收入是: <$TODAYINCOME>");
                dialog.Say("当前系统时间: <$DATETIME>");
                dialog.Say("╔┄┄┄┄┄╦┄┄┄┄┄╦┄┄┄┄┄╦┄┄┄┄┄╗");
                dialog.Say("║ <收回现金/@@withdrawal> ║ <贮藏现金/@@receipts> ║ <控制城门/@treatdoor> ║ <修理城堡/@repaircastle> ║");
                dialog.Say("╠┄┄┄┄┄╬┄┄┄┄┄╬┄┄┄┄┄╬┄┄┄┄┄╣");
                dialog.Say("║ <聘用弓箭/@hirearchers> ║ <防御方式/@commandorder> ║ <攻城信息/@aboutwar> ║ <占领天数/@day> ║");
                dialog.Say("╚┄┄┄┄┄╩┄┄┄┄┄╩┄┄┄┄┄╩┄┄┄┄┄╝");
                return true;
            });

            npc.Page("@day", (context, player, call, dialog) =>
            {
                dialog.Say("占领天数:<$CASTLEGETDAYS>");
                dialog.Say("　");
                dialog.Say("<返 回/@main>");
                return true;
            });

            npc.Page("@aboutwar", (context, player, call, dialog) =>
            {
                dialog.Say("下一次战役记录在:");
                dialog.Say("<$CASTLEWARDATE> , 20:00开始。");
                dialog.Say("　");
                dialog.Say("<详细情况./@listwar>");
                dialog.Say("　");
                dialog.Say("<返 回/@main>");
                return true;
            });

            npc.Page("@listwar", (context, player, call, dialog) =>
            {
                dialog.Say("<$LISTOFWAR>");
                dialog.Say("　");
                dialog.Say("<返 回/@aboutwar>");
                return true;
            });

            npc.Page("@treatdoor", (context, player, call, dialog) =>
            {
                dialog.Say("城门当前状态为:<$CASTLEDOORSTATE>");
                dialog.Say("　");
                dialog.Say("╔┄┄┄┄┄┄╗╔┄┄┄┄┄┄╗╔┄┄┄┄┄┄╗");
                dialog.Say("┆『<关闭城门/@closemaindoor>』┆┆『<打开城门/@openmaindoor>』┆┆『<返回上页/@main>』┆");
                dialog.Say("╚┄┄┄┄┄┄╝╚┄┄┄┄┄┄╝╚┄┄┄┄┄┄╝");
                return true;
            });

            npc.Page("@openmaindoor", (context, player, call, dialog) =>
            {
                context.Api.SetConquestMainDoor(player, 0, true);
                context.Api.MessageBox(player, "城门已经打开。");
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@closemaindoor", (context, player, call, dialog) =>
            {
                context.Api.SetConquestMainDoor(player, 0, false);
                context.Api.MessageBox(player, "城门已经关闭。");
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@repaircastle", (context, player, call, dialog) =>
            {
                dialog.Say("请选择要修理的位置？");
                dialog.Say("　");
                dialog.Say("╔┄┄┄┄┄┄╗╔┄┄┄┄┄┄╗╔┄┄┄┄┄┄╗");
                dialog.Say("┆『<修理城门/@repairdoor>』┆┆『<修理城墙/@repairwalls>』┆┆『<返回上页/@main>』┆");
                dialog.Say("╚┄┄┄┄┄┄╝╚┄┄┄┄┄┄╝╚┄┄┄┄┄┄╝");
                return true;
            });

            npc.Page("@repairdoor", (context, player, call, dialog) =>
            {
                dialog.Say("修理城门所需费用为:<$REPAIRDOORGOLD>金币。");
                dialog.Say("　");
                dialog.Say("╔┄┄┄┄┄┄╗╔┄┄┄┄┄┄╗");
                dialog.Say("┆『<修理城门/@repairdoornow>』┆┆『<返回上页/@repaircastle>』┆");
                dialog.Say("╚┄┄┄┄┄┄╝╚┄┄┄┄┄┄╝");
                return true;
            });

            npc.Page("@repairwalls", (context, player, call, dialog) =>
            {
                dialog.Say("修理城墙所需费用为:<$REPAIRWALLGOLD>金币。");
                dialog.Say("　");
                dialog.Say("╔┄┄┄┄┄┄┄╗ ╔┄┄┄┄┄┄┄╗");
                dialog.Say("┆『<修理城墙一/@repairwallnow1>』┆ ┆『<修理城墙二/@repairwallnow2>』┆");
                dialog.Say("╚┄┄┄┄┄┄┄╝ ╚┄┄┄┄┄┄┄╝");
                dialog.Say("╔┄┄┄┄┄┄┄╗ ╔┄┄┄┄┄┄┄╗");
                dialog.Say("┆『<修理城墙三/@repairwallnow3>』┆ ┆『<返回上一页/@repaircastle>』┆");
                dialog.Say("╚┄┄┄┄┄┄┄╝ ╚┄┄┄┄┄┄┄╝");
                return true;
            });

            npc.Page("@repairdoornow", (context, player, call, dialog) =>
            {
                context.Api.ConquestGate(player, 0, 0);
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@repairwallnow1", (context, player, call, dialog) =>
            {
                context.Api.ConquestWall(player, 0, 1);
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@repairwallnow2", (context, player, call, dialog) =>
            {
                context.Api.ConquestWall(player, 0, 2);
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@repairwallnow3", (context, player, call, dialog) =>
            {
                context.Api.ConquestWall(player, 0, 3);
                dialog.Goto("@main");
                return true;
            });

            npc.Page("@hirearchers", (context, player, call, dialog) =>
            {
                dialog.Say("雇用弓箭手可保护城堡的安全，并维护城堡的治安。");
                dialog.Say("每个弓箭手的雇用费用为<$ARCHERFEE>金币。");
                dialog.Say("╔┄┄┄┄┬┄┄┄┄┬┄┄┄┄┬┄┄┄┄╗");
                dialog.Say("┊聘用<一号/@hirearchernow1>┊聘用<二号/@hirearchernow2>┊聘用<三号/@hirearchernow3>┊聘用<四号/@hirearchernow4>┊");
                dialog.Say("├┄┄┄┄┼┄┄┄┄┼┄┄┄┄┼┄┄┄┄┤");
                dialog.Say("┊聘用<五号/@hirearchernow5>┊聘用<六号/@hirearchernow6>┊聘用<七号/@hirearchernow7>┊聘用<八号/@hirearchernow8>┊");
                dialog.Say("├┄┄┄┄┼┄┄┄┄┼┄┄┄┄┼┄┄┄┄┼┄┄╗");
                dialog.Say("┊聘用<九号/@hirearchernow9>┊聘用<十号/@hirearchernow10>┊聘用<11号/@hirearchernow11>┊聘用<12号/@hirearchernow12>┊<返回/@main>┊");
                dialog.Say("╚┄┄┄┄┴┄┄┄┄┴┄┄┄┄┴┄┄┄┄┴┄┄╝");
                return true;
            });

            for (var i = 1; i <= 12; i++)
            {
                var archerIndex = i;
                var pageKey = "@hirearchernow" + i;
                npc.Page(pageKey, (context, player, call, dialog) =>
                {
                    context.Api.ConquestGuard(player, 0, archerIndex);
                    return true;
                });
            }

            npc.Page("@commandorder", (context, player, call, dialog) =>
            {
                dialog.Say("守卫们正在进行沙巴克的防御工作,你想改变他们?");
                dialog.Say("　");
                dialog.Say("╔┄┄┄┄┬┄┄┄┄┬┄┄╗");
                dialog.Say("┊<正常防守/@guardrule_normalnow>┊<进攻来者/@guardrule_pkattack>┊<返回/@main>┊");
                dialog.Say("╚┄┄┄┄┴┄┄┄┄┴┄┄╝");
                return true;
            });

            npc.Page("@guardrule_normalnow", (context, player, call, dialog) =>
            {
                dialog.Say("防守方式已经更改，守卫们已经目前处于正常防御状态.");
                dialog.Say("　");
                dialog.Say("<返回/@commandorder>");
                return true;
            });

            npc.Page("@guardrule_pkattack", (context, player, call, dialog) =>
            {
                dialog.Say("防守方式已经更改，守卫们已经目前处于对来犯者进攻状态.");
                dialog.Say("　");
                dialog.Say("<返回/@commandorder>");
                return true;
            });

            npc.Page("@@withdrawal", (context, player, call, dialog) =>
            {
                context.Api.TakeConquestGold(player, 0, ParseInputAmount(call));
                return true;
            });

            npc.Page("@@receipts", (context, player, call, dialog) =>
            {
                context.Api.StoreConquestGold(player, 0, ParseInputAmount(call));
                return true;
            });

            npc.Page("@@sendmsg", (context, player, call, dialog) =>
            {
                context.Api.SendConquestMessage(player, 0, call.Input);
                return true;
            });
            RegisterExit(npc);
        }

        private static int ParseInputAmount(NpcPageCall call)
        {
            return int.TryParse(call?.Input ?? string.Empty, out var amount) ? amount : 0;
        }

        private static bool RestorePrayerNecklace(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (player == null
                || !context.Api.HasEquippedItem(player, Grobal2.U_NECKLACE, "祈福项链")
                || !context.Api.HasItem(player, "祝福油", 1))
            {
                context.Api.MessageBox(player, "需要佩带祈福项链+祝福油1瓶才可进行复原");
                return true;
            }

            if (context.Api.GetEquippedItemValue(player, Grobal2.U_NECKLACE, 10) == 1)
            {
                context.Api.MessageBox(player, "当前佩带的〈祈福项链〉已做过复原");
                return true;
            }

            var roll = context.Api.RandomMValue(player, 2, 1, 1000);
            if (roll >= 531 && roll < 551 && !context.Api.CheckBagSpace(player, "祈祷项链", 1))
            {
                context.Api.MessageBox(player, "背包空间或负重不足，无法复原祈福项链。");
                return true;
            }

            if (!context.Api.TakeItem(player, "祝福油", 1))
            {
                context.Api.MessageBox(player, "扣除祝福油失败，请稍后再试。");
                return true;
            }

            context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 10, 1);

            if (roll < 501)
            {
                SetPrayerNecklaceCombatValues(context, player, 6, false, false);
            }
            else if (roll < 521)
            {
                SetPrayerNecklaceCombatValues(context, player, 6, true, false);
            }
            else if (roll < 531)
            {
                SetPrayerNecklaceCombatValues(context, player, 6, true, true);
            }
            else if (roll < 551)
            {
                context.Api.TakeEquippedItem(player, Grobal2.U_NECKLACE, "祈福项链");
                context.Api.GiveItem(player, "祈祷项链", 1);
                dialog.Say("　");
                dialog.Say("不是吧！<祈福项链>怎么会变成<祈祷项链>呢？发生了什么？");
                dialog.Say("你这家伙也太幸运了！");
                return true;
            }
            else
            {
                SetPrayerNecklaceCombatValues(context, player, 4, false, false);
            }

            context.Api.CloseNpcDialog(player, call);
            return true;
        }

        private static void SetPrayerNecklaceCombatValues(ScriptContext context, TPlayObject player, int scDcMcMaxExclusive, bool includeMagicDodge, bool includeLuck)
        {
            var dc = context.Api.RandomMValue(player, 3, scDcMcMaxExclusive);
            var mc = context.Api.RandomMValue(player, 4, scDcMcMaxExclusive);
            var sc = context.Api.RandomMValue(player, 5, scDcMcMaxExclusive);
            context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 2, dc);
            context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 3, mc);
            context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 4, sc);

            if (includeMagicDodge)
            {
                var magicDodge = context.Api.RandomMValue(player, 6, 5);
                context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 0, magicDodge);
            }

            if (includeLuck)
            {
                var luck = context.Api.RandomMValue(player, 7, 4);
                context.Api.SetEquippedItemValue(player, Grobal2.U_NECKLACE, 1, luck);
            }
        }

        private static void RegisterExit(NpcFileRegistry npc)
        {
            npc.Page("@exit", (context, player, call, dialog) =>
            {
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }
    }
}
