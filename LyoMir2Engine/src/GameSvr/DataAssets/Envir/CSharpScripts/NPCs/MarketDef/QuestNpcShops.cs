using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/quest-npc-shops")]
    public sealed class QuestNpcShops : IScriptModule
    {
        private const string MysteryCaveList = "QuestDiary/神秘洞口名单.txt";
        private const string FateBladeList = "QuestDiary/命运之刃名单.txt";
        private const string BlackIronGloveList = "QuestDiary/黑铁手套名单.txt";

        public void Register(ScriptRegistry registry)
        {
            RegisterQuestBoard(registry.Npcs.For("Market_Def/任务NPC/任务-3"));
            RegisterMysteryShop(registry.Npcs.For("Market_Def/任务NPC/商店-Q016"));
            RegisterMazeGuide(registry.Npcs.For("Market_Def/任务NPC/迷宫-Q011"));
            RegisterJailer(registry.Npcs.For("Market_Def/任务NPC/牢头-B346"));
            RegisterHermit(registry.Npcs.For("Market_Def/任务NPC/老人-1"));
            RegisterTailor(registry.Npcs.For("Market_Def/任务NPC/衣服-2"));
            RegisterBlacksmithMessenger(registry.Npcs.For("Market_Def/任务NPC/铁匠-0120"));
            RegisterSeniorWarrior(registry.Npcs.For("Market_Def/任务NPC/武士-0114"));
            RegisterFateBladeBlacksmith(registry);
            RegisterInnHost(registry.Npcs.For("Market_Def/任务NPC/客栈-0148"));
            RegisterRechargeNpc(registry.Npcs.For("Market_Def/元宝充值-0"));
            RegisterRechargeNpc(registry.Npcs.For("Market_Def/元宝充值-3"));
            RegisterMarriagePriest(registry.Npcs.For("Market_Def/封魔谷/月老-M101"));
        }

        private static void RegisterQuestBoard(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "<任务名称>          <任务要求等级>          <任务可接次数>",
                "<[神秘商店]/@rw01>            35级                  一次",
                "<[黑铁手套]/@rw02>            37级                每天一次",
                "<[神秘商店]/@rw03>            40级                  不限",
                "<[祈福项链]/@rw04>            42级                  不限",
                "<[命运之刃]/@rw05>            43级                每天一次",
                "<[神秘洞口]/@rw06>            45级                每天一次");

            RegisterFlagQuest(npc, "@rw01", "@01rw", 35, 100, "神秘商店", "你已完成此任务", null);
            RegisterQuestStartTeleport(npc, "@01rw", "Q011", 13, 10);
            RegisterFlagQuest(npc, "@rw02", "@02rw", 37, 101, "黑铁手套", "比奇的屠夫正在找你，快去吧！", BlackIronGloveList);
            RegisterSetFlagMessage(npc, "@02rw", 101, "比奇的屠夫正在找人帮忙");
            RegisterFlagQuest(npc, "@rw03", "@01rw", 40, 0, "神秘商店", null, null);
            RegisterFlagQuest(npc, "@rw04", "@04rw", 42, 102, "祈福项链", "比奇的项链店老板正在找你，快去吧！", null);
            RegisterSetFlagMessage(npc, "@04rw", 102, "比奇的项链店老板正在找人帮忙");
            RegisterFlagQuest(npc, "@rw05", "@05rw", 43, 105, "命运之刃", "带上1块纯度大于10的金矿去找比奇武器店老板", FateBladeList);
            RegisterSetFlagMessage(npc, "@05rw", 105, "带上1块纯度大于10的金矿去比奇<卫家店>");
            RegisterFlagQuest(npc, "@rw06", "@06rw", 45, 107, "神秘洞口", "苍月岛的首饰店老板正在找你", MysteryCaveList);
            RegisterSetFlagMessage(npc, "@06rw", 107, "苍月岛的首饰店老板正在找人帮忙");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterFlagQuest(
            NpcFileRegistry npc,
            string pageKey,
            string confirmPageKey,
            int level,
            int flag,
            string questName,
            string alreadyStartedMessage,
            string dailyList)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!string.IsNullOrWhiteSpace(dailyList) && context.Api.CheckNameList(player, dailyList))
                {
                    context.Api.MessageBox(player, "今天你已经完成此任务");
                    return true;
                }

                if (flag > 0 && context.Api.GetFlag(player, flag))
                {
                    context.Api.MessageBox(player, alreadyStartedMessage ?? "你已完成此任务");
                    return true;
                }

                if (!context.Api.CheckLevel(player, ">=", level))
                {
                    dialog.Say(level + "级才可接此任务");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("确定开始[" + questName + "]任务吗？");
                dialog.Say("<[确定]/" + confirmPageKey + ">        <[取消]/@exit>");
                return true;
            });
        }

        private static void RegisterSetFlagMessage(NpcFileRegistry npc, string pageKey, int flag, string message)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.SetFlag(player, flag, true);
                context.Api.CloseNpcDialog(player, call);
                context.Api.MessageBox(player, message);
                return true;
            });
        }

        private static void RegisterQuestStartTeleport(NpcFileRegistry npc, string pageKey, string mapName, int x, int y)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, mapName, x, y);
                return true;
            });
        }

        private static void RegisterMysteryShop(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("恭喜你来到传说中的“神秘商店”下列物品你只能挑选一项来购买，");
                dialog.Say("购买完毕我将直接把你送回土城");
                dialog.Say("<炼狱/@b1>        价格：1根金条+5块持久10以上金矿");
                dialog.Say("<银蛇/@b2>        价格：1根金条+4块持久10以上金矿");
                dialog.Say("<魔杖/@b3>        价格：1根金条+3块持久10以上金矿");
                if (context.Api.CheckLevel(player, ">", 39))
                {
                    dialog.Say("<祝福油/@b4>      价格：100元宝");
                    dialog.Say("<神水/@b5>        价格：100元宝");
                    dialog.Say("<鹿血/@b6>        价格：100元宝");
                    dialog.Say("<修复神水/@b7>    价格：100元宝                <准备不足 返回土城/@hui>");
                }
                else
                {
                    dialog.Say("<祝福油>      价格：??????");
                    dialog.Say("<神水>        价格：??????");
                    dialog.Say("<鹿血>        价格：??????");
                    dialog.Say("<修复神水>    价格：??????                 <准备不足 返回土城/@hui>");
                }

                return true;
            });

            RegisterTeleport(npc, "@hui", "3", 330, 330);
            RegisterMysteryWeapon(npc, "@b1", "炼狱", 5, "价格：金条+5块持久10以上金矿");
            RegisterMysteryWeapon(npc, "@b2", "银蛇", 4, "价格：金条+4块持久10以上金矿");
            RegisterMysteryWeapon(npc, "@b3", "魔杖", 3, "价格：金条+3块持久10以上金矿");
            RegisterMysteryGameGoldItem(npc, "@b4", "祝福油", incrementG5: true);
            RegisterMysteryGameGoldItem(npc, "@b5", "神水", incrementG5: false);
            RegisterMysteryGameGoldItem(npc, "@b6", "鹿血", incrementG5: false);
            RegisterMysteryGameGoldItem(npc, "@b7", "修复神水", incrementG5: false);
        }

        private static void RegisterMysteryWeapon(NpcFileRegistry npc, string pageKey, string rewardItem, int mineCount, string failMessage)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "金条", 1)
                    || !context.Api.HasItem(player, "金矿", mineCount)
                    || !context.Api.CheckItemDuraEvaluation(player, "金矿", 10))
                {
                    context.Api.MessageBox(player, failMessage);
                    return true;
                }

                context.Api.TakeItem(player, "金条", 1);
                context.Api.TakeItem(player, "金矿", mineCount);
                context.Api.GiveItem(player, rewardItem, 1);
                context.Api.SetFlag(player, 100, true);
                context.Api.Teleport(player, "3", 330, 330);
                return true;
            });
        }

        private static void RegisterMysteryGameGoldItem(NpcFileRegistry npc, string pageKey, string itemName, bool incrementG5)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGameGold(player, ">", 99) || context.Api.TakeGameGold(player, 100) != 100)
                {
                    context.Api.MessageBox(player, "价格：100元宝");
                    return true;
                }

                context.Api.GiveItem(player, itemName, 1);
                if (incrementG5)
                {
                    context.Api.IncrementGlobalInt("G5", 1);
                }

                context.Api.Teleport(player, "3", 330, 330);
                return true;
            });
        }

        private static void RegisterMazeGuide(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "恭喜你通过迷宫考验，但是要到达神秘商店，还有个更大的迷宫",
                "等着你，你现在要去接受新的考验吗？",
                "<进入[天地迷宫]/@jin>",
                "<放弃/@exit>");
            RegisterTeleport(npc, "@jin", "Q012", 57, 57);
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterJailer(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "牢犯匕首", 1))
                {
                    dialog.Say("　");
                    dialog.Say("没事赶紧走，这里没你要找的人！");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("来的正好，正要处决杀人狂徒，有胆子的话就留下来");
                dialog.Say("参观参观吧！");
                dialog.Say("<将[牢犯匕首]交给牢头/@rw01>");
                dialog.Say("<赶紧离开/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.TakeItem(player, "牢犯匕首", 1) && context.Api.GiveItem(player, "仇人的头颅", 1))
                {
                    dialog.Say("　");
                    dialog.Say("把这玩意交给比奇〈书店老板〉，他肯定会重谢你的！");
                }

                return true;
            });
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterHermit(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "精灵头盔", 1))
                {
                    context.Api.BreakTimeRecall(player);
                    dialog.Say("　");
                    dialog.Say("蛇毒已解，麻烦你帮我把这顶头盔送到我女儿那里保管");
                    dialog.Say("<你女儿是谁？/@rw03>");
                    dialog.Say("<我休息一会先/@exit>");
                    return true;
                }

                if (context.Api.HasItem(player, "蛇毒", 1))
                {
                    dialog.Say("我有一顶<漂亮的精灵头盔>，被古墓的骷髅趁我睡着的时候偷走");
                    dialog.Say("那骷髅戴上这顶头盔竟然获得重生，披上了红色外衣，刀枪不入！");
                    dialog.Say("只有依靠蛇毒才能将头盔的威力暂时克制，借此打败红色骷髅");
                    dialog.Say("年轻人你愿意喝下蛇毒帮我去夺回<精灵头盔>吗？");
                    dialog.Say("<晚辈甘愿冒死为前辈夺回头盔/@rw01>");
                    dialog.Say("<啊？要喝下这瓶蛇毒？有没有搞错？/@exit2>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("老夫长年隐居于此……");
                return true;
            });
            npc.Page("@exit2", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "老夫对蛇毒颇有研究，有老夫在，不会有事的！");
                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@rw01",
                "　",
                "喝下蛇毒你有300秒时间来打败红色骷髅，不管是否成功",
                "300秒后你必须回到这里解毒，不然将有生命危险！",
                "<我准备好了/@rw02>",
                "<我还没准备好/@exit>");
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (context.Api.GetPlayerCountOnMap("Q001") >= 1)
                {
                    context.Api.MessageBox(player, "有人正在挑战红色骷髅，请稍候……");
                    return true;
                }

                if (!context.Api.TakeItem(player, "蛇毒", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "没时间跟你开玩笑！");
                    return true;
                }

                context.Api.MonClear(player, "Q001");
                context.Api.MonGenEx("Q001", 10, 10, "骷髅精灵5", 1, 2);
                context.Api.TimeRecallMinutes(player, 5);
                context.Api.Teleport(player, "Q001", 0, 0);
                context.Api.LocalMessage(player, "提示：你中了蛇毒！", MsgColor.Red, MsgType.Say);
                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@rw03",
                "　",
                "我女儿就是在土城开客栈的〈林小姐〉啊！",
                "<我晕/@exit>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterTailor(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "凤凰翎毛", 1))
                {
                    dialog.Say("　");
                    dialog.Say("我正在为比奇国王赶制一件凤凰战衣，马上就要完工了");
                    dialog.Say("却发现凤凰翎毛缺了不少，你能帮我找来吗？我高价收购！");
                    dialog.Say("<我有一根 高价卖你/@rw01>");
                    dialog.Say("<比奇杂货老板让我给你带来一根/@rw02>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("很高兴见到你，<$USERNAME>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (!context.Api.TakeItem(player, "凤凰翎毛", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "没时间跟你开玩笑！");
                    return true;
                }

                context.Api.GiveGold(player, 500);
                context.Api.MessageBox(player, "拿好你的报酬！");
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (!context.Api.TakeItem(player, "凤凰翎毛", 1))
                {
                    return true;
                }

                dialog.Say("　");
                dialog.Say("杂货老板只让你带来一根羽毛吗？");
                dialog.Say("<是的/@exit2>");
                dialog.Say("<还让我带来了口信/@@InPutString8>");
                return true;
            });
            npc.RequestInput("@@InPutString8", (context, player, call, input, dialog) =>
            {
                if (string.Equals((input ?? string.Empty).Trim(), "八月初八凤凰回家", StringComparison.Ordinal))
                {
                    context.Api.GiveItem(player, "蛇毒", 1);
                    dialog.Say("　");
                    dialog.Say("沃玛森林里有个隐居的〈老人〉，你赶紧把这瓶<蛇毒>送到他那里！");
                    dialog.Say("记住一定要赶在八月初八之前送到！");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("你是不是记错了？");
                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@exit2",
                "　",
                "谢谢你，也帮我谢谢杂货老板！");
        }

        private static void RegisterBlacksmithMessenger(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "肉包", 1))
                {
                    dialog.Say("　");
                    dialog.Say("这里的买卖不好做啊！我都准备改行了。。。。。。");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("哦，是比奇卖肉老板娘托你来给我送包子的吧！");
                dialog.Say("她家的包子就是好吃，我求了好长时间，这才给我送来！");
                dialog.Say("年轻人辛苦你拉！");
                dialog.Say("<为前辈服务是应该的/@exit>");
                dialog.Say("<肉包送到 我还有事先走了/@rw01>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.TakeItem(player, "肉包", 1) && context.Api.GiveItem(player, "玉水晶", 1))
                {
                    dialog.Say("　");
                    dialog.Say("年轻人先别急着走啊！");
                    dialog.Say("将这块稀有的<玉水晶>送到土城[手镯店老板]那里！");
                    dialog.Say("她急等着用呢！");
                    dialog.Say("<好的 我现在就给你送去/@exit>");
                }

                return true;
            });
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterSeniorWarrior(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.CheckNameList(player, FateBladeList))
                {
                    context.Api.MessageBox(player, "每天只有一次机会");
                    return true;
                }

                if (context.Api.HasItem(player, "佛牌", 1) && context.Api.CheckLevel(player, ">=", 43))
                {
                    dialog.Say("　");
                    dialog.Say("你是怎么找到我的？比奇城的铁匠？你怎么知道他是我的徒弟的？");
                    dialog.Say("你想和我说话就要和我玩石头剪子布的游戏，实际上是很难的，");
                    dialog.Say("同时需要运气，而猜错只能从头开始这个任务了！");
                    dialog.Say("<玩石头剪子布/@rw01>");
                    dialog.Say("<离 开/@exit>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("你叫什么？");
                dialog.Say("<$USERNAME>？");
                dialog.Say("好名字！");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                context.Api.RandomMValue(player, 3, 3);
                dialog.Say("　");
                dialog.Say("高级武士：“准备好了吗？3 2 1 开始！”");
                dialog.Say("<石头/@st>");
                dialog.Say("<剪子/@jz>");
                dialog.Say("<布/@bu>");
                return true;
            });
            RegisterRockPaperScissors(npc, "@st", new[] { "布", "石头", "剪子" }, winningValue: 2);
            RegisterRockPaperScissors(npc, "@jz", new[] { "石头", "剪子", "布" }, winningValue: 2);
            RegisterRockPaperScissors(npc, "@bu", new[] { "剪子", "布", "石头" }, winningValue: 2);
            MarketShopCommon.RegisterRawPage(npc, "@rw02",
                "有一本《<命运之书>》，记载了命运之刃的全部铸造工艺！",
                "拿到《<命运之书>》就可以直接去找我的那个铁匠徒弟，他会",
                "帮你重新打造一把你想要的<命运之刃>！",
                "不过，这本书被\"命运教主\"抢走，而它被我关在<命运囚笼>里",
                "你想挑战\"命运教主\"抢回<命运之书>吗？",
                "<挑战命运教主/@rw03> <限时180秒>",
                "<放弃任务/@exit>");
            npc.Page("@rw03", (context, player, call, dialog) =>
            {
                if (context.Api.CheckNameList(player, FateBladeList))
                {
                    context.Api.MessageBox(player, "每天只有一次挑战机会");
                    return true;
                }

                if (context.Api.GetPlayerCountOnMap("T118") >= 1)
                {
                    context.Api.MessageBox(player, "有人正在挑战，请稍候……");
                    return true;
                }

                if (!context.Api.TakeItem(player, "佛牌", 1))
                {
                    return true;
                }

                context.Api.SetFlag(player, 105, false);
                context.Api.AddNameList(player, FateBladeList);
                context.Api.MonClear(player, "T118");
                context.Api.MonGenEx("T118", 14, 17, "命运教主", 1, 2);
                context.Api.TimeRecall(player, 180);
                context.Api.Teleport(player, "T118", 0, 0);
                context.Api.LocalMessage(player, "限时挑战180秒…", MsgColor.Red, MsgType.Say);
                return true;
            });
            RegisterTeleport(npc, "@出来", "0114", 0, 0);
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterFateBladeBlacksmith(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/任务NPC/打铁-0";
            var npc = registry.Npcs.For(npcFileName);

            registry.RegisterNpcShop(new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                stdModes: new[] { 5, 6 },
                services: NpcShopServices.SpecialRepair));

            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.GetFlag(player, 106))
                {
                    var progress = context.Api.IncrementMValue(player, 6, 1);
                    if (progress > 9 && context.Api.CheckBagSpace(player, "命运之刃", 1))
                    {
                        context.Api.SetMValue(player, 6, 0);
                        context.Api.SetFlag(player, 106, false);
                        dialog.Say("　");
                        dialog.Say("你的<命运之刃>已经完成，请拿好哦！");
                        dialog.Goto("@jiasx");
                        return true;
                    }

                    dialog.Say("　");
                    dialog.Say("你的<命运之刃>正在努力打造中！请耐心等候……");
                    return true;
                }

                if (context.Api.HasItem(player, "命运之书", 1))
                {
                    if (!context.Api.TakeItem(player, "命运之书", 1))
                    {
                        return true;
                    }

                    context.Api.SetFlag(player, 106, true);
                    dialog.Say("　");
                    dialog.Say(player?.m_sCharName + "，尊师傅之命，我将为你打造<命运之刃>");
                    dialog.Say("<当命运之刃第一次被你拿在手中，其属性将会发生变化>  <最高7点>");
                    dialog.Say("<至于如何变化，那就是你的命运了，也是这把刀的命运了！>");
                    dialog.Say("请给我几个小时时间，我来帮你打造这把<命运之刃>……");
                    return true;
                }

                if (context.Api.HasItem(player, "介绍信", 1))
                {
                    dialog.Say("是戒指店老板让你来找我的吗？他怎么随便把这个秘密告诉你呢？");
                    dialog.Say("既然你已经知道了，说明你和这兵器有缘，我就对你指点一二吧！");
                    dialog.Say("这件兵器名字叫<命运之刃>，<COLOR=clYellow 基础属性：攻击12-16>");
                    dialog.Say("传说这件兵器可以左右命运，指引拥有者走向光明的未来！");
                    dialog.Say("目前我只能说这么多，更多的情况只有去问我的老恩师了");
                    dialog.Say("<铁匠的老恩师/@rw01>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("最初的无痕修理第一人就是在下，从此再也不需要担心装备持久");
                dialog.Say("被慢慢磨光了！");
                dialog.Say("<特殊修理/@s_repair>");
                dialog.Say("<关 闭/@exit>");
                return true;
            });

            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.TakeItem(player, "介绍信", 1))
                {
                    context.Api.GiveItem(player, "佛牌", 1);
                    dialog.Say("　");
                    dialog.Say("我的老恩师就是高级武士之家的〈高级武士〉，你去找他的");
                    dialog.Say("时候麻烦帮我把这<佛牌>带给他，他一定会很开心的！");
                    return true;
                }

                context.Api.CloseNpcDialog(player, call);
                return true;
            });

            npc.Page("@jiasx", (context, player, call, dialog) =>
            {
                GiveRandomFateBlade(context, player);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@s_repair",
                "要修理武器吗？",
                "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@s_repair",
                "已经修好了。",
                "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterInnHost(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "精灵头盔", 1))
                {
                    dialog.Say("　");
                    dialog.Say("这是我父亲丢失的<精灵头盔>，怎么会在你这儿？");
                    dialog.Say("<归还精灵头盔/@rw01>");
                    dialog.Say("<精灵头盔怎么没属性？/@rw02>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("本客栈新开赌场一间，有时间来捧场啊！！！");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@rw02",
                "　",
                "这精灵头盔是由精灵森林里灵鹿的鹿皮、鹿角、鹿骨制作而成",
                "原始状态下属性是隐藏的，要用<鹿血>洗后才会显现 <最高7点整体属性>",
                "<清洗[精灵头盔]的属性/@rw02A>",
                "<返回/@main>");

            npc.Page("@rw02A", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "精灵头盔", 1))
                {
                    context.Api.MessageBox(player, "鹿血只能清洗精灵头盔");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("我会替你清洗背包中的第一件<精灵头盔>。");
                dialog.Say("<开始清洗/@UPGRADEDLGITEM>");
                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@UPGRADEDLGITEM", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "精灵头盔", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "鹿血只能清洗精灵头盔");
                    return true;
                }

                if (context.Api.GetBagItemValue(player, "精灵头盔", 10) == 1)
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "这个精灵头盔已经清洗过了");
                    return true;
                }

                if (!context.Api.TakeItem(player, "鹿血", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "鹿血只能清洗精灵头盔");
                    return true;
                }

                context.Api.SetBagItemValue(player, "精灵头盔", 10, 1);
                var firstValueIndex = context.Api.RandomMValue(player, 11, 2);
                var secondValueIndex = context.Api.RandomMValue(player, 12, 5);
                context.Api.IncrementBagItemValue(player, "精灵头盔", firstValueIndex, 4);
                if (context.Api.RollChance(1, 10))
                {
                    context.Api.IncrementBagItemValue(player, "精灵头盔", secondValueIndex, 5);
                }

                context.Api.CloseNpcDialog(player, call);
                context.Api.LocalMessage(player, "提示：精灵头盔清洗完毕!!!", MsgColor.Green, MsgType.Hint);
                return true;
            });

            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.CheckNameList(player, BlackIronGloveList))
                {
                    context.Api.MessageBox(player, "今天你已经完成此任务");
                    return true;
                }

                if (context.Api.HasItem(player, "精灵头盔", 1) && context.Api.HasItem(player, "鹿茸", 1))
                {
                    context.Api.TakeItem(player, "精灵头盔", 1);
                    context.Api.TakeItem(player, "鹿茸", 1);
                    context.Api.SetFlag(player, 101, false);
                    context.Api.AddNameList(player, BlackIronGloveList);
                    dialog.Say("　");
                    dialog.Say("真不知道该如何感谢你，我这有一只<黑铁手套>你喜欢不？");
                    dialog.Say("喜欢的话可以送你，不喜欢就送你点别的！");
                    dialog.Say("<喜欢/@rw03>");
                    dialog.Say("<不喜欢/@rw04>");
                    return true;
                }

                if (context.Api.HasItem(player, "精灵头盔", 1))
                {
                    dialog.Say("　");
                    dialog.Say("这精灵头盔已经破损了，找些新鲜<鹿茸>来我修补一下吧！");
                }

                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@rw03",
                "　",
                "想要<黑铁手套>没问题，先回答我几个问题吧！",
                "<好的/@rw05>",
                "<真罗嗦/@rw04>");

            MarketShopCommon.RegisterRawPage(npc, "@rw05",
                "　",
                "风风雨雨十几载，你是否依然热爱着这片曾经另你热血沸腾",
                "的玛法大陆？",
                "<是的 从未改变/@rw04>",
                "<不 她伤了我的心/@rw06>");

            MarketShopCommon.RegisterRawPage(npc, "@rw06",
                "　",
                "时光已经倒流，你又回到了原点，此刻的你还是当年的你吗？",
                "<是的 从未改变/@rw07>",
                "<不 我已凋零/@rw04>");

            MarketShopCommon.RegisterRawPage(npc, "@rw07",
                "　",
                "是什么让你再次踏上传奇之路，此刻站在我的面前？",
                "<传奇是我一生无法割舍的爱/@rw08>",
                "<传奇是我一生铭刻于心的痛/@rw04>");

            npc.Page("@rw08", (context, player, call, dialog) =>
            {
                context.Api.GiveItem(player, "黑铁手套", 1);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });

            npc.Page("@rw04", (context, player, call, dialog) =>
            {
                context.Api.GiveItem(player, "祝福油", 1);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void GiveRandomFateBlade(ScriptContext context, TPlayObject player)
        {
            var branch = context.Api.RandomDValue(player, 6, 5);
            switch (branch)
            {
                case 0:
                    context.Api.RandomMValue(player, 6, 1, 6);
                    context.Api.GiveItemWithValue(player, "命运之刃", 1, 0, context.Api.GetMValue(player, 6));
                    break;
                case 1:
                    context.Api.RandomMValue(player, 6, 1, 8);
                    context.Api.GiveItemWithValue(player, "命运之刃", 1, 1, context.Api.GetMValue(player, 6));
                    break;
                case 2:
                    context.Api.RandomMValue(player, 6, 1, 8);
                    context.Api.GiveItemWithValue(player, "命运之刃", 1, 2, context.Api.GetMValue(player, 6));
                    break;
                case 3:
                    context.Api.RandomMValue(player, 6, 1, 6);
                    context.Api.GiveItemWithValue(player, "命运之刃", 1, 3, context.Api.GetMValue(player, 6));
                    break;
                default:
                    context.Api.RandomMValue(player, 6, 1, 6);
                    context.Api.GiveItemWithValue(player, "命运之刃", 1, 5, context.Api.GetMValue(player, 6));
                    break;
            }
        }

        private static void RegisterRechargeNpc(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "亲爱的玩家：<$USERNAME>，欢迎来到[<$SERVERNAME>]",
                "<COLOR=clRed 元宝用于购买辅助性物品(如：喇叭、烟花)以及玩家之间交易流通>",
                "可登陆记忆传奇官网：www.aresm2.com 进行自主充值",
                "支持：网银、手机卡、点卡等",
                "如果你已经进行了充值，请点击这里领取→[<领取元宝/@元宝>]",
                "在游戏中输入命令：<COLOR=clFuchsia @元宝> 可即时领取                  <离开/@exit>");

            npc.Page("@元宝", (context, player, call, dialog) =>
            {
                LomScripts.SystemScripts._00Default.CustomCommandHooks.ClaimRechargeGameGold(context, player);
                return true;
            });

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterMarriagePriest(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎你来婚姻圣殿，你来这里一定有你想做的",
                "我能帮你些什么呢？",
                "在结婚的时后,系统会自动为你们点然光环和火把",
                "┏━━━━━┳━━━━━┳━━━━━┓",
                "┃<我想要结婚/@marry>┃<我想要离婚/@unmarry>┃<返回封魔谷/@hui>┃",
                "┗━━━━━┻━━━━━┻━━━━━┛");

            RegisterTeleport(npc, "@hui", "4", 241, 202);

            MarketShopCommon.RegisterRawPage(npc, "@Marry",
                "<$USERNAME>,你和你的心上人一起来了吗.?",
                "结婚可是双方自愿的,如果你们准备好了.",
                "请面对面站好.!再向对方<求婚/@Agree>..!",
                "不管你的求婚有没有成功.都需要给我一个求婚戒指..!",
                "<还没准备好/@Exit>");

            npc.Page("@Agree", (context, player, call, dialog) =>
            {
                if (!ValidateMarriageRequest(context, player, call, dialog, out var partner))
                {
                    return true;
                }

                if (!context.Api.TakeEquippedItem(player, Grobal2.U_RIGHTHAND, "求婚戒指"))
                {
                    context.Api.MessageBox(player, "你没求婚戒指.弄到求婚戒指再来找我吧.!");
                    dialog.Goto("@Main");
                    return true;
                }

                BeginMarriage(context, player, partner, call, dialog);
                return true;
            });

            npc.Page("@StartMarry", (context, player, call, dialog) =>
            {
                if (IsMarried(player))
                {
                    context.Api.MessageBox(player, "你都结过婚了.还来注册结婚.想犯重婚罪呀.!");
                    dialog.Goto("@Main");
                    return true;
                }

                if (player?.m_btGender == PlayGender.Man)
                {
                    dialog.Say("婚礼现在正式开始.");
                    dialog.Say("你愿意娶对方为妻.并照顾她一生一世吗.?");
                    dialog.Say("<我愿意/@RequestMarry>");
                    return true;
                }

                if (player?.m_btGender == PlayGender.WoMan)
                {
                    dialog.Say("婚礼现在正式开始.");
                    dialog.Say("请耐心等待你心爱的人向你求婚");
                    return true;
                }

                return true;
            });

            npc.Page("@RequestMarry", (context, player, call, dialog) =>
            {
                if (IsMarried(player))
                {
                    context.Api.MessageBox(player, "你都结过婚了.还来注册结婚，想犯重婚罪呀.!");
                    dialog.Goto("@Main");
                    return true;
                }

                if (player?.m_btGender != PlayGender.Man || !TryGetFacingPlayer(player, out var partner) || partner.m_btGender != PlayGender.WoMan)
                {
                    context.Api.MessageBox(player, "你们二个面对面站好呀.不要乱动.!");
                    return true;
                }

                if (!player.m_boStartMarry || !partner.m_boStartMarry)
                {
                    context.Api.MessageBox(player, "婚礼尚未开始，请重新向月老求婚。");
                    dialog.Goto("@Main");
                    return true;
                }

                context.Api.PlayEffect(player, 78);
                context.Api.PlayEffect(player, 78);
                context.Api.PlayEffect(player, 78);
                context.Api.GlobalMessage(string.Format(M2Share.g_sMarryManAnswerQuestionMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
                context.Api.GlobalMessage(string.Format(M2Share.g_sMarryManAskQuestionMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
                context.Api.ScriptSendMessage("[" + player.m_sCharName + "]正在:" + context.Api.GetCurrentMap(player) + context.Api.GetCurrentX(player) + ":" + context.Api.GetCurrentY(player) + "求婚.并放出一心一意的烟花表示诚心、[" + player.m_sCharName + "]的朋友快跟他一起放一心一意支持他~~。", 0);
                context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@RevMarry");
                dialog.Goto("@WateMarry");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@WateMarry",
                "你已向对方求婚.请耐心等待对方的答复.!");

            npc.Page("@RevMarry", (context, player, call, dialog) =>
            {
                if (IsMarried(player))
                {
                    context.Api.MessageBox(player, "你都结过婚了.还来注册结婚.想犯重婚罪呀.!");
                    dialog.Goto("@Main");
                    return true;
                }

                dialog.Say("对方向你求婚.你是否答应嫁给他.?");
                dialog.Say("<我愿意/@ResposeMarry>");
                dialog.Say("<我不愿意/@ResposeMarryFail>");
                return true;
            });

            npc.Page("@ResposeMarry", (context, player, call, dialog) =>
            {
                if (IsMarried(player))
                {
                    context.Api.MessageBox(player, "你都结过婚了.还来注册结婚.想犯重婚罪呀.!");
                    dialog.Goto("@Main");
                    return true;
                }

                if (player?.m_btGender != PlayGender.WoMan || !TryGetFacingPlayer(player, out var partner) || partner.m_btGender != PlayGender.Man)
                {
                    context.Api.MessageBox(player, "对方没站好位置.");
                    return true;
                }

                if (!player.m_boStartMarry || !partner.m_boStartMarry)
                {
                    context.Api.MessageBox(player, "求婚请求已经失效。");
                    dialog.Goto("@Main");
                    return true;
                }

                CompleteMarriage(context, player, partner, call, dialog);
                return true;
            });

            npc.Page("@ResposeMarryFail", (context, player, call, dialog) =>
            {
                if (TryGetFacingPlayer(player, out var partner) && player.m_boStartMarry && partner.m_boStartMarry)
                {
                    player.m_boStartMarry = false;
                    partner.m_boStartMarry = false;
                    context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@EndMarryFail");
                    context.Api.GlobalMessage(string.Format(M2Share.g_sMarryWoManDenyMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
                    context.Api.GlobalMessage(string.Format(M2Share.g_sMarryWoManCancelMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
                }

                dialog.Goto("@EndMarryFail");
                return true;
            });

            RegisterMessageClosePage(npc, "@EndMarry", "你们二个已经成为了一对全法夫妻了.");
            RegisterMessageClosePage(npc, "@EndMarryFail", "结婚失败.");
            RegisterMessageClosePage(npc, "@MarryDirErr", "对方没站好位置.");
            RegisterMessageClosePage(npc, "@MarryCheckDir", "请站好位置.");
            RegisterMessageClosePage(npc, "@HumanTypeErr", "你变态呀.既然选择一个非人类作为结婚对象.");
            RegisterMessageClosePage(npc, "@MarrySexErr", "你变态呀.既然同性恋.");

            npc.Page("@unmarry", (context, player, call, dialog) =>
            {
                if (!IsMarried(player))
                {
                    context.Api.MessageBox(player, "你都没结婚离什么婚.?");
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                if (!TryGetFacingPlayer(player, out var partner))
                {
                    dialog.Goto(IsFacingNonPlayer(player) ? "@UnMarryTypeErr" : "@UnMarryCheckDir");
                    return true;
                }

                if (partner.m_sDearName != player.m_sCharName)
                {
                    dialog.Goto("@UnMarryCheckDir");
                    return true;
                }

                context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@StartUnMarry");
                dialog.Goto("@StartUnMarry");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@UnMarryCheckDir",
                "要离婚是吧.?离婚是二个人的事.必须二个人对面对站好位置.",
                "如果人来不了你只能选择强行离婚姻了.!",
                "<我要强行离婚/@FUnMarry>",
                "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@UnMarryTypeErr",
                "你对面站了个什么东西.怎么不太象人来的.!",
                "<返回/@main>");

            npc.Page("@StartUnMarry", (context, player, call, dialog) =>
            {
                if (player?.m_btGender == PlayGender.Man)
                {
                    dialog.Say("是否确定真的要与你共事多年的妻子离婚吗.?");
                    dialog.Say("<确定/@RequestUnMarry>");
                    return true;
                }

                if (player?.m_btGender == PlayGender.WoMan)
                {
                    dialog.Say("你的老公现在向我请求离婚.是不是愿意协议离婚.?");
                    dialog.Say("<确定/@RequestUnMarry>");
                    return true;
                }

                return true;
            });

            npc.Page("@RequestUnMarry", (context, player, call, dialog) =>
            {
                if (!IsMarried(player))
                {
                    dialog.Goto("@ExeMarryFail");
                    return true;
                }

                if (!TryGetFacingPlayer(player, out var partner))
                {
                    dialog.Goto(IsFacingNonPlayer(player) ? "@UnMarryTypeErr" : "@UnMarryCheckDir");
                    return true;
                }

                if (partner.m_sDearName != player.m_sCharName)
                {
                    dialog.Goto("@UnMarryCheckDir");
                    return true;
                }

                player.m_boStartUnMarry = true;
                if (partner.m_boStartUnMarry)
                {
                    CompleteMutualUnmarry(context, player, partner, call, dialog);
                    return true;
                }

                context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@RevUnMarry");
                dialog.Goto("@WateUnMarry");
                return true;
            });

            npc.Page("@ResposeUnMarry", (context, player, call, dialog) =>
            {
                if (!IsMarried(player))
                {
                    dialog.Goto("@ExeMarryFail");
                    return true;
                }

                if (!TryGetFacingPlayer(player, out var partner))
                {
                    dialog.Goto(IsFacingNonPlayer(player) ? "@UnMarryTypeErr" : "@UnMarryCheckDir");
                    return true;
                }

                if (partner.m_sDearName != player.m_sCharName)
                {
                    dialog.Goto("@UnMarryCheckDir");
                    return true;
                }

                player.m_boStartUnMarry = true;
                if (partner.m_boStartUnMarry)
                {
                    CompleteMutualUnmarry(context, player, partner, call, dialog);
                    return true;
                }

                dialog.Goto("@WateUnMarry");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@WateUnMarry",
                "你已向对方发出离婚请求.请耐心等待对方的答复.!");
            MarketShopCommon.RegisterRawPage(npc, "@RevUnMarry",
                "对方向你离婚请求,你是否答应离婚.?",
                "<我愿意/@RequestUnMarry>",
                "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@ExeMarryFail",
                "你都没结过婚.跑来做什么.?",
                "<返回/@main>");

            npc.Page("@fUnMarry", (context, player, call, dialog) =>
            {
                if (!IsMarried(player) || !context.Api.HasItem(player, "金砖", 1))
                {
                    context.Api.MessageBox(player, "要收一块金砖作为手续费.你没有金砖.我不能让你离婚.!");
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                if (!context.Api.TakeItem(player, "金砖", 1))
                {
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                ForceUnmarry(context, player, call, dialog);
                return true;
            });

            RegisterMessageClosePage(npc, "@UnMarryEnd", "呵呵.你已经脱离苦海了..");

            RegisterWeddingCakeStep(npc, "@庆典蛋糕1", new[] { 79, 80, 81 }, "@庆典蛋糕2");
            RegisterWeddingCakeStep(npc, "@庆典蛋糕2", new[] { 80, 81, 82 }, "@庆典蛋糕3");
            RegisterWeddingCakeStep(npc, "@庆典蛋糕3", new[] { 81, 82, 83 }, "@庆典蛋糕4");
            RegisterWeddingCakeStep(npc, "@庆典蛋糕4", new[] { 82, 83, 81 }, "@庆典蛋糕5");
            RegisterWeddingCakeStep(npc, "@庆典蛋糕5", new[] { 78, 83, 81 }, "@庆典蛋糕6");
            RegisterWeddingCakeStep(npc, "@庆典蛋糕6", new[] { 78, 79, 81 }, "@庆典蛋糕1");

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static bool ValidateMarriageRequest(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog, out TPlayObject partner)
        {
            partner = null;
            if (IsMarried(player))
            {
                context.Api.MessageBox(player, "你都结过婚了.还来注册结婚.想犯重婚罪呀.!");
                dialog.Goto("@Main");
                return false;
            }

            if (!TryGetFacingPlayer(player, out partner))
            {
                context.Api.MessageBox(player, "你们二个面对面站好呀.不要乱动.!");
                dialog.Goto("@Main");
                return false;
            }

            if (IsMarried(partner))
            {
                context.Api.MessageBox(player, "对方已经结过婚了.是不是想犯重婚罪呀.!");
                dialog.Goto("@Main");
                return false;
            }

            if (player?.m_btGender != PlayGender.Man)
            {
                context.Api.MessageBox(player, "只有男的向女的求婚.还没见过大姑娘向小伙子求婚的.!");
                dialog.Goto("@Main");
                return false;
            }

            if (partner.m_btGender == PlayGender.Man)
            {
                context.Api.MessageBox(player, "你变态呀.想搞同性恋.!");
                dialog.Goto("@Main");
                return false;
            }

            if (!context.Api.CheckLevel(player, ">=", 30))
            {
                context.Api.MessageBox(player, "结婚要求你的等级必须30级或以上.小伙子努力练好级再来找我.!");
                dialog.Goto("@Main");
                return false;
            }

            var partnerState = context.ForPlayer(partner);
            if (partnerState == null || !partnerState.TryRead(out var partnerHotState) || partnerHotState.Level <= 19)
            {
                context.Api.MessageBox(player, "你的对象还没成年.等她长大点再来吧.小伙子不要心急嘛.!");
                dialog.Goto("@Main");
                return false;
            }

            if (!context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND, "求婚戒指"))
            {
                context.Api.MessageBox(player, "你没求婚戒指.弄到求婚戒指再来找我吧.!");
                dialog.Goto("@Main");
                return false;
            }

            if (context.Api.HasEquippedItemStandardBindFlag(player, Grobal2.U_RIGHTHAND, GoodItem.BindNoWeddingRing))
            {
                context.Api.MessageBox(player, "婚戒禁用此类戒指");
                dialog.Goto("@Main");
                return false;
            }

            return true;
        }

        private static void BeginMarriage(ScriptContext context, TPlayObject player, TPlayObject partner, NpcPageCall call, NpcDialog dialog)
        {
            player.m_boStartMarry = true;
            partner.m_boStartMarry = true;
            if (player.m_btGender == PlayGender.Man && partner.m_btGender == PlayGender.WoMan)
            {
                context.Api.GlobalMessage(string.Format(M2Share.g_sStartMarryManMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
                context.Api.GlobalMessage(string.Format(M2Share.g_sStartMarryManAskQuestionMsg, "月老", player.m_sCharName, partner.m_sCharName), MsgColor.Green, MsgType.Say);
            }

            context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@StartMarry");
            dialog.Goto("@StartMarry");
        }

        private static void CompleteMarriage(ScriptContext context, TPlayObject bride, TPlayObject groom, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.GlobalMessage(string.Format(M2Share.g_sMarryWoManAnswerQuestionMsg, "月老", bride.m_sCharName, groom.m_sCharName), MsgColor.Green, MsgType.Say);
            context.Api.GlobalMessage(string.Format(M2Share.g_sMarryWoManGetMarryMsg, "月老", bride.m_sCharName, groom.m_sCharName), MsgColor.Green, MsgType.Say);
            bride.m_boStartMarry = false;
            groom.m_boStartMarry = false;
            bride.m_sDearName = groom.m_sCharName;
            bride.m_DearHuman = groom;
            groom.m_sDearName = bride.m_sCharName;
            groom.m_DearHuman = bride;
            bride.RefShowName();
            groom.RefShowName();
            context.Api.PlayEffect(bride, 78);
            context.Api.PlayEffect(bride, 79);
            context.Api.PlayEffect(bride, 80);
            context.Api.ScriptSendMessage("[" + bride.m_sCharName + "]接受求婚,并在:" + context.Api.GetCurrentMap(bride) + context.Api.GetCurrentX(bride) + ":" + context.Api.GetCurrentY(bride) + "处开心的放出6种烟花、大家恭喜二位新人百年好合~白头偕老。", 0);
            context.Api.OpenNpcPage(groom, call, "Market_Def/封魔谷/月老-M101", "@EndMarry");
            context.Api.DelayDefaultNpcPageMilliseconds(bride, "Market_Def/封魔谷/月老-M101", 2000, "@庆典蛋糕1");
            dialog.Goto("@EndMarry");
        }

        private static void CompleteMutualUnmarry(ScriptContext context, TPlayObject player, TPlayObject partner, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.GlobalMessage("[月老]: 我宣布" + partner.m_sCharName + " 与" + player.m_sCharName + "  正式脱离夫妻关系。", MsgColor.Green, MsgType.Say);
            player.m_sDearName = string.Empty;
            partner.m_sDearName = string.Empty;
            player.m_btMarryCount++;
            partner.m_btMarryCount++;
            player.m_boStartUnMarry = false;
            partner.m_boStartUnMarry = false;
            player.RefShowName();
            partner.RefShowName();
            context.Api.OpenNpcPage(partner, call, "Market_Def/封魔谷/月老-M101", "@UnMarryEnd");
            dialog.Goto("@UnMarryEnd");
        }

        private static void ForceUnmarry(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            var dearName = player.m_sDearName ?? string.Empty;
            context.Api.GlobalMessage("[月老]: 我宣布" + player.m_sCharName + " 与" + dearName + "  已经正式脱离夫妻关系!!!", MsgColor.Green, MsgType.Say);
            var partner = context.Api.FindOnlinePlayer(dearName);
            if (partner != null)
            {
                partner.m_sDearName = string.Empty;
                partner.m_btMarryCount++;
                partner.RefShowName();
            }

            player.m_sDearName = string.Empty;
            player.m_btMarryCount++;
            player.RefShowName();
            dialog.Goto("@UnMarryEnd");
        }

        private static void RegisterWeddingCakeStep(NpcFileRegistry npc, string pageKey, int[] effects, string nextPageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 3) >= 60)
                {
                    context.Api.SetMValue(player, 3, 0);
                    context.Api.ClearDelayGoto(player);
                    return true;
                }

                context.Api.IncrementMValue(player, 3, 2);
                for (var i = 0; i < effects.Length; i++)
                {
                    context.Api.PlayEffect(player, effects[i]);
                }

                context.Api.DelayDefaultNpcPageMilliseconds(player, "Market_Def/封魔谷/月老-M101", 2000, nextPageKey);
                return true;
            });
        }

        private static void RegisterMessageClosePage(NpcFileRegistry npc, string pageKey, string message)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, message);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static bool IsMarried(TPlayObject player)
        {
            return !string.IsNullOrEmpty(player?.m_sDearName);
        }

        private static bool TryGetFacingPlayer(TPlayObject player, out TPlayObject partner)
        {
            partner = null;
            var pose = player?.GetPoseCreate();
            if (pose is TPlayObject playObject && playObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT && playObject.GetPoseCreate() == player)
            {
                partner = playObject;
                return true;
            }

            return false;
        }

        private static bool IsFacingNonPlayer(TPlayObject player)
        {
            var pose = player?.GetPoseCreate();
            return pose != null && pose.m_btRaceServer != Grobal2.RC_PLAYOBJECT;
        }

        private static void RegisterRockPaperScissors(NpcFileRegistry npc, string pageKey, string[] npcMoves, int winningValue)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                var result = context.Api.GetMValue(player, 3);
                if (result == 0)
                {
                    context.Api.TakeItem(player, "佛牌", 1);
                    context.Api.SetFlag(player, 105, false);
                    context.Api.AddNameList(player, FateBladeList);
                    dialog.Say("　");
                    dialog.Say("高级武士：“我出的是<" + npcMoves[0] + "> 你输了！”");
                    dialog.Say("<我明天再来/@exit>");
                    return true;
                }

                if (result == 1)
                {
                    dialog.Say("　");
                    dialog.Say("高级武士：“我出的是<" + npcMoves[1] + "> 平局！”");
                    dialog.Say("<再来/@rw01>");
                    return true;
                }

                if (result == winningValue)
                {
                    dialog.Say("　");
                    dialog.Say("高级武士：“我出的是<" + npcMoves[2] + "> 你赢了！”");
                    dialog.Say("<打听[命运之刃]的下落/@rw02>");
                }

                return true;
            });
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
