using GameSvr.Scripting;
using SystemModule;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/bi-qi-city-shops")]
    public sealed class BiQiCityShops : IScriptModule
    {
        private const string CaveNameList = "QuestDiary/神秘洞口名单.txt";

        public void Register(ScriptRegistry registry)
        {
            RegisterAllPurposeShop(registry);
            RegisterIllegalAllPurposeShop(registry, "Market_Def/比奇城/不法-DM011");
            RegisterIllegalQuestShop(registry);
            RegisterBookShop(registry, "Market_Def/比奇城/小书-0132", includeQuestPages: false);
            RegisterBookShop(registry, "Market_Def/比奇城/书店-0", includeQuestPages: true);
            RegisterWeaponShop(registry);
            RegisterArmorShop(registry);
            RegisterSmallPotionShop(registry);
            RegisterPotionShop(registry);
            RegisterRingShop(registry);
            RegisterBraceletShop(registry);
            RegisterNecklaceShop(registry);
            RegisterGroceryShop(registry);
            RegisterMeatShop(registry);
            RegisterStorageShop(registry, "Market_Def/比奇城/麦家铺子-0125");
            RegisterStorageShop(registry, "Market_Def/比奇城/蛇仓-2");
            RegisterSnakeGroceryShop(registry);
        }

        private static void RegisterAllPurposeShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/万能-0";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: AllPurposeStdModes(),
                goods: AllPurposeGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            RegisterAllPurposePages(registry.Npcs.For(npcFileName), "亲爱的玩家：<$USERNAME>，欢迎来到[<$SERVERNAME>]");
        }

        private static void RegisterSnakeGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/蛇杂-2";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: AllPurposeStdModes(),
                goods: AllPurposeGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            RegisterAllPurposePages(registry.Npcs.For(npcFileName), "亲爱的玩家：<$USERNAME>，欢迎来到[<$SERVERNAME>]");
        }

        private static void RegisterIllegalAllPurposeShop(ScriptRegistry registry, string npcFileName)
        {
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: AllPurposeStdModes(),
                goods: AllPurposeGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 200));

            RegisterAllPurposePages(registry.Npcs.For(npcFileName), "还记得我么？呵呵，好久不见拉~~~~~~");
        }

        private static void RegisterIllegalQuestShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/不法-DM001";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: AllPurposeStdModes(),
                goods: AllPurposeGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 200));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("　");
                dialog.Say("还记得我么？呵呵，好久不见拉~~~~~~");
                dialog.Say("你需要点什么呢？");
                dialog.Say("<买/@buy> 东西");
                dialog.Say("<卖/@sell> 东西");
                if (context.Api.HasItem(player, "三眼手镯(晶)", 1))
                {
                    dialog.Say("<三眼手镯(晶)/@rw01>");
                }

                dialog.Say("<离开/@exit>");
                return true;
            });
            RegisterRawPage(npc, "@rw01",
                "　",
                "<继续任务/@rw02>",
                "<三眼手镯淬炼/@cui>");
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "三眼手镯(晶)", 1)
                    && context.Api.TakeItem(player, "三眼手镯(晶)", 1)
                    && context.Api.GiveItem(player, "铁镖", 1))
                {
                    dialog.Say("　");
                    dialog.Say("将这<铁镖>交到比奇〈杂货铺老板〉的手上，让他代卖一下！");
                }

                return true;
            });
            RegisterRawPage(npc, "@cui",
                "　",
                "想要把这<三眼手镯(晶)>淬炼成真正的<三眼手镯>需要祝福油1瓶",
                "不过，淬炼是有风险的，请想清楚后再进行！",
                "<开始淬炼[三眼手镯(晶)]/@cui01>",
                "<返回/@main>");
            npc.Page("@cui01", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "三眼手镯(晶)", 1)
                    || !context.Api.HasItem(player, "祝福油", 1))
                {
                    context.Api.MessageBox(player, "三眼手镯(晶)+祝福油才可完成淬炼");
                    return true;
                }

                context.Api.TakeItem(player, "三眼手镯(晶)", 1);
                context.Api.TakeItem(player, "祝福油", 1);
                context.Api.RandomDValue(player, 9, 50);
                context.Api.Goto(dialog, "@cui02");
                return true;
            });
            npc.Page("@cui02", (context, player, call, dialog) =>
            {
                context.Api.IncrementMValue(player, 9, 1);
                context.Api.DelayGotoMilliseconds(player, call, 500, "@1");
                dialog.Say("三眼手镯");
                dialog.Say("正在淬炼，请稍等……");
                return true;
            });
            npc.Page("@1", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 9) < 20)
                {
                    context.Api.DelayGotoMilliseconds(player, call, 500, "@cui02");
                    dialog.Say("三眼手镯(晶)");
                    dialog.Say("正在淬炼，请稍等…");
                    return true;
                }

                context.Api.Goto(dialog, "@cui03");
                return true;
            });
            npc.Page("@cui03", (context, player, call, dialog) =>
            {
                if (context.Api.GetDValue(player, 9) == 9)
                {
                    context.Api.GiveItem(player, "三眼手镯", 1);
                    context.Api.SetMValue(player, 9, 0);
                    context.Api.SetDValue(player, 9, 0);
                    context.Api.LocalMessage(player, "提示：三眼手镯淬炼成功!!!", MsgColor.Blue, MsgType.Say);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                context.Api.SetMValue(player, 9, 0);
                context.Api.SetDValue(player, 9, 0);
                context.Api.LocalMessage(player, "提示：三眼手镯淬炼失败!!!", MsgColor.Red, MsgType.Say);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
            RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "想卖点什么东西？装备、药品、卷轴，都可以！", "<返 回/@Main>");
        }

        private static void RegisterWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/卫家店-0103";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43 },
                goods: MarketShopCommon.WeaponGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临。请问有什么事情帮忙吗？");
                dialog.Say("<买/@buy>武器");
                dialog.Say("<卖/@sell>武器");
                dialog.Say("<修理/@repair>武器");
                dialog.Say("<特殊修理/@s_repair>");
                if (context.Api.GetFlag(player, 105))
                {
                    dialog.Say("<赊帐/@rw01>");
                }

                dialog.Say("<关 闭/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckItemDuraEvaluation(player, "金矿", 10))
                {
                    context.Api.MessageBox(player, "本店从来不赊帐！");
                    return true;
                }

                context.Api.TakeItem(player, "金矿", 1);
                context.Api.GiveItem(player, "寒铁戒指", 1);
                dialog.Say("　");
                dialog.Say("我把金矿拿走了，你只需把<寒铁戒指>交给〈土城戒指店老板〉");
                dialog.Say("咱就消帐");
                return true;
            });
            RegisterWeaponPages(npc);
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/安家布衣-0106";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: MarketShopCommon.ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterArmorPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterSmallPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/小药-0119";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: SmallPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            MarketShopCommon.RegisterPotionPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/夏家-0";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: MarketShopCommon.FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            MarketShopCommon.RegisterPotionPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterBookShop(ScriptRegistry registry, string npcFileName, bool includeQuestPages)
        {
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 4 },
                goods: MarketShopCommon.BookGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            if (includeQuestPages)
            {
                RegisterBookQuestPages(npc);
            }
            else
            {
                MarketShopCommon.RegisterBookPages(npc);
            }
        }

        private static void RegisterBookQuestPages(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "仇人的头颅", 1))
                {
                    dialog.Say("　");
                    dialog.Say("呜呜呜呜呜呜呜呜呜呜呜呜呜呜呜……呜呜呜呜呜……");
                    dialog.Say("我终于等到这一天了，呜呜呜呜呜……");
                    dialog.Say("<解读[无字天书]/@exit2>");
                    dialog.Say("<你哭完我再来好了/@rw03>");
                    return true;
                }

                if (context.Api.HasItem(player, "无字天书", 1))
                {
                    dialog.Say("　");
                    dialog.Say("你从哪得到的这本《无字天书》？");
                    dialog.Say("让我瞧瞧，呃……这里面记载了一些<神秘洞口>的进入方法……");
                    dialog.Say("<[神秘洞口]在哪?/@rw01>");
                    dialog.Say("<怎么进入[神秘洞口]?/@rw02>");
                    return true;
                }

                SayBookShopMain(dialog);
                return true;
            });
            RegisterRawPage(npc, "@rw01",
                "　",
                "玛法大陆上存在着很多无法进入的洞口，你没发现过吗？",
                "这些都口一般人是无法进入的，谁也不知道洞口里面是什么",
                "是恶魔的巢穴？还是宝藏的藏匿之地？无从考究！");
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "无字天书", 1)
                    && context.Api.TakeItem(player, "无字天书", 1)
                    && context.Api.GiveItem(player, "战神油", 1))
                {
                    dialog.Say("　");
                    dialog.Say("《无字天书》先存放在我这儿，我研究研究，你先帮我把这");
                    dialog.Say("<战神油>送到白日门〈武器店老板〉那里，他等着急用呢！");
                }

                return true;
            });
            RegisterRawPage(npc, "@exit2",
                "　",
                "抱歉，我已经不能自抑……呜呜呜呜呜……");
            npc.Page("@rw03", (context, player, call, dialog) =>
            {
                if (!context.Api.GetFlag(player, 107))
                {
                    context.Api.MessageBox(player, "好的，让我先哭会儿！");
                    return true;
                }

                if (context.Api.CheckNameList(player, CaveNameList))
                {
                    context.Api.MessageBox(player, "每天只能探察一个神秘洞口");
                    return true;
                }

                if (context.Api.HasItem(player, "仇人的头颅", 1))
                {
                    context.Api.TakeItem(player, "仇人的头颅", 1);
                    context.Api.SetFlag(player, 107, false);
                    context.Api.RandomMValue(player, 10, 8);
                    context.Api.AddNameList(player, CaveNameList);
                    dialog.Say("　");
                    dialog.Say("等等……好吧……我们开始……");
                    dialog.Say("你走的这段时间我已经解读完成了这本《无字天书》");
                    dialog.Say("并且找到了进入<神秘洞口>的办法");
                    dialog.Say("<进入[神秘洞口]的方法/@rw04>");
                }

                return true;
            });
            npc.Page("@rw04", (context, player, call, dialog) =>
            {
                var entry = CaveEntries[Math.Clamp(context.Api.GetMValue(player, 10), 0, CaveEntries.Length - 1)];
                context.Api.GiveItem(player, entry.Gem, 1);
                context.Api.LocalMessage(player, "神秘洞口所在地图：" + entry.Map, MsgColor.Blue, MsgType.Say);
                context.Api.LocalMessage(player, "神秘洞口大致坐标：" + entry.MessageCoord, MsgColor.Blue, MsgType.Say);
                dialog.Say("　");
                dialog.Say("神秘洞口之一：");
                dialog.Say("<所在地图>：" + entry.Map);
                dialog.Say("<大致坐标>：" + entry.DisplayCoord);
                dialog.Say("带上这颗<" + entry.Gem + ">就可以进入");
                return true;
            });
            RegisterBookTradePages(npc);
        }

        private static void RegisterRingShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/戒指店-0105";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23 },
                goods: MarketShopCommon.RingGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情吗？",
                "<购买/@buy>戒指",
                "<出售/@sell>戒指",
                "<修理/@repair>戒指",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            RegisterRawPage(npc, "@buy", "要买戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "@sell", "要卖戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "@repair", "要修理戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "~@repair", "修理得还算不错。", "<返 回/@main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterBraceletShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/手镯店-0105";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 24, 26 },
                goods: MarketShopCommon.BraceletGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterRawPage(npc, "@main",
                "欢迎. 我可以帮你什么吗?",
                "<购买/@buy>手镯",
                "<出售/@sell>手镯",
                "<修理/@repair>手镯",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            RegisterRawPage(npc, "@buy", "请选择你要购买的手镯.", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "您出售哪种手镯?", "我们也处理手套.", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "你可以修理各种手镯,手套.", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterNecklaceShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/项链店-0105";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 20, 19, 21 },
                goods: MarketShopCommon.NecklaceGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (context.Api.GetFlag(player, 102))
                {
                    dialog.Say("<$USERNAME>. 你能帮我个忙吗?");
                    dialog.Say("<购买/@buy>项链");
                    dialog.Say("<出售/@sell>项链");
                    dialog.Say("<修理/@repair>项链");
                    dialog.Say("<特殊修理/@s_repair>");
                    dialog.Say("<项链店老板的请求/@rw01>                          <关闭/@exit>");
                    return true;
                }

                dialog.Say("欢迎. 我可以帮你什么吗?");
                dialog.Say("<购买/@buy>项链");
                dialog.Say("<出售/@sell>项链");
                dialog.Say("<修理/@repair>项链");
                dialog.Say("<特殊修理/@s_repair>");
                dialog.Say("<关闭/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "纯银", 1))
                {
                    context.Api.TakeItem(player, "纯银", 1);
                    context.Api.Goto(dialog, "@0");
                    return true;
                }

                if (context.Api.GetFlag(player, 103))
                {
                    dialog.Say("　");
                    dialog.Say("赶紧把<银矿>和<工钱>交给土城的铁匠啊！！！");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("我准备做一条项链，为比奇国王祈福，但没有品质好的材料");
                dialog.Say("你能帮我找一块<纯度10以上的银矿>吗？");
                dialog.Say("<我这正好有一块/@rw02>");
                dialog.Say("<我现在就去找/@exit>");
                return true;
            });
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckItemDuraEvaluation(player, "银矿", 10))
                {
                    dialog.Say("　");
                    dialog.Say("哪呢？");
                    return true;
                }

                context.Api.GiveItem(player, "铁匠的工钱", 1);
                context.Api.SetFlag(player, 103, true);
                dialog.Say("　");
                dialog.Say("麻烦你跑一趟<土城武器店>，将银矿交给〈铁匠〉冶炼一下");
                dialog.Say("提取高纯度的白银我好制作项链！");
                dialog.Say("这是给<铁匠的工钱>，拿好！千万别丢了啊！");
                return true;
            });
            RegisterNecklaceBuildPages(npc);
            RegisterRawPage(npc, "@buy", "您要买项链吗?", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "您出售哪种项链?", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "您要修理项链吗?", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/杂货-0";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: BiQiGroceryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 20));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临，有什么事情吗？");
                dialog.Say("<买/@buy>东西");
                dialog.Say("<卖/@sell>东西");
                if (context.Api.HasItem(player, "铁镖", 1))
                {
                    dialog.Say("<代售铁镖/@rw01>");
                }
                else
                {
                    dialog.Say("<月卡/@yueka>使用说明");
                }

                dialog.Say("<关 闭/@exit>");
                return true;
            });
            RegisterRawPage(npc, "@yueka",
                "　",
                "月卡使用说明",
                "35级以后必须使用月卡，否则将无法正常游戏",
                "月卡可以提前使用，但不能重复累计",
                "<返回/@main>");
            RegisterRawPage(npc, "@rw01",
                "　",
                "哦，你是小李派来的啊，他竟然让我帮他卖铁镖？",
                "这年头谁会用那玩意啊？",
                "<我跑一趟不容易 您就收下吧/@rw02>",
                "<我也这么认为/@exit>");
            RegisterRawPage(npc, "@rw02",
                "　",
                "收下也可以，但你要帮我个小忙",
                "<没问题/@rw03>",
                "<我不干/@exit>");
            npc.Page("@rw03", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "铁镖", 1)
                    && context.Api.TakeItem(player, "铁镖", 1)
                    && context.Api.GiveItem(player, "凤凰翎毛", 1))
                {
                    dialog.Say("　");
                    dialog.Say("铁镖我收下了，你帮我把这<凤凰翎毛>交给毒蛇山谷的〈米氏〉");
                    dialog.Say("并告诉她“八月初八凤凰回家”");
                }

                return true;
            });
            RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "这里还有蜡烛，随机传送卷，地牢逃脱卷等等.", "<返 回/@Main>");
        }

        private static void RegisterMeatShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/比奇城/肉店-0";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 40 },
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎，在这里你可以把挖到的肉卖给我！");
                dialog.Say("<买/@buy> 肉");
                dialog.Say("<卖/@sell> 肉");
                if (context.Api.GetFlag(player, 101))
                {
                    dialog.Say("<屠夫的求助/@rw>");
                }

                dialog.Say("<离 开/@exit>");
                return true;
            });
            RegisterRawPage(npc, "@buy", "你想买点什么？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "给我看看你的东西。", "<返 回/@Main>");
            RegisterRawPage(npc, "@rw",
                "　",
                "最近店里需要一些特殊品质的高级鹿肉，你能帮忙找来吗？",
                "其实很简单，<3块品质8以上的鹿肉>就可以!",
                "<我现在就去找/@exit>",
                "<已经找到了/@rw01>                              <我没时间/@exit>");
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, "肉", 3))
                {
                    context.Api.MessageBox(player, "别开玩笑，赶紧去找！");
                    return true;
                }

                context.Api.TakeItem(player, "肉", 3);
                context.Api.GiveItem(player, "肉包", 1);
                dialog.Say("　");
                dialog.Say("这是毒蛇山谷的铁匠要的肉包，麻烦你替我跑一趟吧");
                dialog.Say("<我现在就去/@exit>");
                dialog.Say("<我不能白帮你跑腿/@rw02>");
                dialog.Say("<没空/@exit>");
                return true;
            });
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                context.Api.GiveGold(player, 200);
                dialog.Say("　");
                dialog.Say("钱给你了，你可别半路开溜呀！！！");
                dialog.Say("<放心吧 马上送到/@exit>");
                return true;
            });
        }

        private static void RegisterStorageShop(ScriptRegistry registry, string npcFileName)
        {
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: Array.Empty<int>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Storage | NpcShopServices.BuyBack,
                priceRate: 100));

            StorageExchangeShopPages.RegisterStorageExchangePages(
                registry,
                npcFileName,
                new[]
                {
                    "需要帮什么忙吗？",
                    "目前不收保管费，请多利用。"
                },
                includeTradePages: false,
                includePotionBind: true);
        }

        private static void RegisterNecklaceBuildPages(NpcFileRegistry npc)
        {
            npc.Page("@0", (context, player, call, dialog) =>
            {
                context.Api.IncrementMValue(player, 1, 1);
                context.Api.DelayGotoMilliseconds(player, call, 100, "@1");
                dialog.Say("　");
                dialog.Say("　 ◆");
                dialog.Say("◇ ╀ ◇    <祈福项链>正在打造中，请稍等……");
                dialog.Say("　 ◇");
                return true;
            });
            RegisterDelayedBuildFrame(npc, "@1", "@2",
                "　 ◇",
                "◇ ┾ ◆    <祈福项链>正在打造中，请稍等…",
                "　 ◇");
            RegisterDelayedBuildFrame(npc, "@2", "@3",
                "　 ◇",
                "◇ ╁ ◇    <祈福项链>正在打造中，请稍等……",
                "　 ◆");
            npc.Page("@3", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 1) < 30)
                {
                    context.Api.DelayGotoMilliseconds(player, call, 100, "@0");
                    dialog.Say("　");
                    dialog.Say("　 ◇");
                    dialog.Say("◆ ┽ ◇    <祈福项链>正在打造中，请稍等…");
                    dialog.Say("　 ◇");
                    return true;
                }

                context.Api.SetMValue(player, 1, 0);
                context.Api.ClearDelayGoto(player);
                context.Api.CloseNpcDialog(player, call);
                context.Api.GiveItem(player, "祈福项链", 1);
                context.Api.SetFlag(player, 102, false);
                context.Api.MessageBox(player, "<祈福项链>已经打造完成，请将它亲手献给〈比奇国王〉");
                return true;
            });
        }

        private static void RegisterDelayedBuildFrame(NpcFileRegistry npc, string pageKey, string nextPageKey, params string[] lines)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.DelayGotoMilliseconds(player, call, 100, nextPageKey);
                dialog.Say("　");
                dialog.Say(lines);
                return true;
            });
        }

        private static void RegisterAllPurposePages(NpcFileRegistry npc, string greeting)
        {
            RegisterRawPage(npc, "@main",
                "　",
                greeting,
                "你需要点什么呢？",
                "<买/@buy> 东西",
                "<卖/@sell> 东西",
                "<离开/@exit>");
            RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "想卖点什么东西？装备、药品、卷轴，都可以！", "<返 回/@Main>");
        }

        private static void RegisterWeaponPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@buy", "请挑选要购买的物品。", "<返 回/@main>");
            RegisterRawPage(npc, "@sell", "请放上去要卖的武器。", "<返 回/@main>");
            RegisterRawPage(npc, "@repair", "要修理武器吗？", "<返 回/@main>");
            RegisterRawPage(npc, "~@repair", "已经修好了。", "<返 回/@main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void SayBookShopMain(NpcDialog dialog)
        {
            dialog.Say("欢迎，你想买些修炼的书吗？");
            dialog.Say("<买/@buy>  书");
            dialog.Say("<卖/@sell>  书");
            dialog.Say("<[询问高级技能书的出处]/@helpbooks>");
            dialog.Say("<离 开/@exit>");
        }

        private static void RegisterBookTradePages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@buy", "请选择你想要买的书。", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "给我看看你的书。", "<返 回/@Main>");
            RegisterRawPage(npc, "@helpbooks",
                "　",
                "我这里只卖初级技能书，其他技能书可以在各种<僵尸>身上获得，",
                "象《半月弯刀》《野蛮冲撞》《烈火剑法》《地狱雷光》《魔法盾》",
                "《圣言术》《冰咆哮》《困魔咒》《群体治疗术》《召唤神兽》这些",
                "高级技能书只能在<尸王>身上获得！",
                "<返回/@main>");
            RegisterEmptyCommandPage(npc, "@repair");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterShop(ScriptRegistry registry, string npcFileName, NpcShopDefinition definition)
        {
            registry.RegisterNpcShop(definition);
            registry.Npcs.For(npcFileName).Page("@exit", (context, player, call, dialog) => true);
        }

        private static void RegisterRawPage(NpcFileRegistry npc, string pageKey, params string[] lines)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                dialog.Say(lines);
                return true;
            });
        }

        private static void RegisterEmptyCommandPage(NpcFileRegistry npc, string pageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) => true);
        }

        private static int[] AllPurposeStdModes()
        {
            return new[] { 10, 11, 19, 20, 21, 22, 23, 24, 25, 26, 30, 5, 6, 15, 0 };
        }

        private static NpcShopGoodDefinition[] AllPurposeGoods()
        {
            return new[]
            {
                Good("蜡烛", 20, 10),
                Good("随机传送卷", 20, 10),
                Good("地牢逃脱卷", 20, 10),
                Good("金创药(小量)", 100, 3),
                Good("魔法药(小量)", 100, 3),
                Good("金创药(中量)", 100, 3),
                Good("魔法药(中量)", 100, 3),
                Good("太阳水", 500, 3)
            };
        }

        private static NpcShopGoodDefinition[] SmallPotionGoods()
        {
            return new[]
            {
                Good("金创药(小量)", 100, 3),
                Good("魔法药(小量)", 100, 3),
                Good("金创药(中量)", 100, 3),
                Good("魔法药(中量)", 100, 3)
            };
        }

        private static NpcShopGoodDefinition[] BiQiGroceryGoods()
        {
            return new[]
            {
                Good("蜡烛", 100, 3),
                Good("随机传送卷", 100, 3),
                Good("地牢逃脱卷", 100, 3),
                Good("随机传送卷包", 100, 3),
                Good("地牢逃脱卷包", 100, 3),
                Good("护身符", 100, 3),
                Good("黄色药粉", 100, 3),
                Good("灰色药粉", 100, 3),
                Good("月卡", 200, 3)
            };
        }

        private static NpcShopGoodDefinition Good(string itemName, ushort count, int refillTimeMinutes)
        {
            return new NpcShopGoodDefinition(itemName, count, refillTimeMinutes);
        }

        private static readonly CaveEntry[] CaveEntries =
        {
            new CaveEntry("八卦宝石(乾)", "死亡棺材", "191，122", "191，122"),
            new CaveEntry("八卦宝石(巽)", "王者禁地", "20，84", "20，84"),
            new CaveEntry("八卦宝石(震)", "祖玛七层三", "47，19", "47，19"),
            new CaveEntry("八卦宝石(兑)", "桃园之门", "20，84", "20，84"),
            new CaveEntry("八卦宝石(离)", "牛魔寺庙大厅", "36，18", "36，18"),
            new CaveEntry("八卦宝石(坤)", "骨魔洞二层", "165，24", "163，23"),
            new CaveEntry("八卦宝石(坎)", "沃玛寺庙一层", "89，295", "89，295"),
            new CaveEntry("八卦宝石(艮)", "抉择之地", "67，230", "67，230")
        };

        private readonly struct CaveEntry
        {
            public CaveEntry(string gem, string map, string messageCoord, string displayCoord)
            {
                Gem = gem;
                Map = map;
                MessageCoord = messageCoord;
                DisplayCoord = displayCoord;
            }

            public string Gem { get; }
            public string Map { get; }
            public string MessageCoord { get; }
            public string DisplayCoord { get; }
        }
    }
}
