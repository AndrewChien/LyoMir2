using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/meng-zhong-town-shops")]
    public sealed class MengZhongTownShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterBookShop(registry);
            RegisterHelmetShop(registry);
            RegisterArmorShop(registry);
            RegisterGloveShop(registry);
            RegisterPotionShop(registry, "Market_Def/盟重土城/罗家铺子-0160");
            RegisterMeatShop(registry);
            RegisterPotionShop(registry, "Market_Def/盟重土城/药店-3");
            RegisterNecklaceShop(registry);
            RegisterRingShop(registry);
            RegisterBraceletShop(registry);
            RegisterBlacksmithShop(registry);
            RegisterMazeWeaponShop(registry);
            RegisterMazeArmorShop(registry);
            RegisterMazeAccessoryShop(registry);
            RegisterMazePotionShop(registry);
            RegisterZumaPavilionVendor(registry);
            RegisterWandererShop(registry);
            RegisterLotteryShop(registry);
            RegisterFootballPortal(registry);
            RegisterFootballJudge(registry);
        }

        private static void RegisterBookShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/书店-0161";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 4 },
                goods: MarketShopCommon.BookGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterBookPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterHelmetShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/头盔店-0149";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 15 },
                goods: new[]
                {
                    MarketShopCommon.Good("青铜头盔", 10, 10),
                    MarketShopCommon.Good("魔法头盔", 10, 10)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情需要我帮忙吗？",
                "<买/@buy>头盔",
                "<卖/@sell>头盔",
                "<修复/@repair>头盔",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "要购买什么吗？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "请放上去要卖的头盔，我给估价。", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "我这里只修复头盔", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "修得还算不错。", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/张家布衣-0149";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11 },
                goods: MarketShopCommon.ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterArmorPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterGloveShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/手套店-0149";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 24, 26 },
                goods: MarketShopCommon.BraceletGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情需要我帮忙吗？",
                "<买/@buy>手套",
                "<卖/@sell>手套",
                "<修复/@repair>手套",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "要购买什么吗？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "请放上去要卖的手套，我给估价。", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "我这里只修复手套", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "修得还算不错。", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterPotionShop(ScriptRegistry registry, string npcFileName)
        {
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: MarketShopCommon.FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            MarketShopCommon.RegisterPotionPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterMeatShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/肉店-3";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 40 },
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎，在这里你可以把挖到的肉卖给我！",
                "<买/@buy> 肉",
                "<卖/@sell> 肉",
                "<离 开/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "你想买点什么？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "给我看看你的东西。", "<返 回/@Main>");
        }

        private static void RegisterNecklaceShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/项链店-0158";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 20, 19, 21 },
                goods: MarketShopCommon.NecklaceGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎. 我可以帮你什么吗?",
                "<购买/@buy>项链",
                "<出售/@sell>项链",
                "<修理/@repair>项链",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "您要买项链吗?", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "您出售哪种项链?", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "您要修理项链吗?", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterRingShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/戒指店-0158";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23 },
                goods: MarketShopCommon.RingGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临，有什么事情吗？");
                dialog.Say("<购买/@buy>戒指");
                dialog.Say("<出售/@sell>戒指");
                dialog.Say("<修理/@repair>戒指");
                dialog.Say("<特殊修理/@s_repair>");
                if (context.Api.HasItem(player, "寒铁戒指", 1))
                {
                    dialog.Say("<以劳抵帐/@rw01>");
                }

                dialog.Say("<关闭/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "寒铁戒指", 1)
                    && context.Api.TakeItem(player, "寒铁戒指", 1)
                    && context.Api.GiveItem(player, "介绍信", 1))
                {
                    dialog.Say("　");
                    dialog.Say("像你这么肯吃苦的年轻人已经不多了，作为奖励你把<介绍信>交给");
                    dialog.Say("比奇西门的〈铁匠〉，他会告诉你一些关于上古兵器的消息");
                }

                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@buy", "要买戒指吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "要卖戒指吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "要修理戒指吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "修理得还算不错。", "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterBraceletShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/手镯店-0158";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 24, 26 },
                goods: MarketShopCommon.BraceletGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎. 我可以帮你什么吗?");
                dialog.Say("<购买/@buy>手镯");
                dialog.Say("<出售/@sell>手镯");
                dialog.Say("<修理/@repair>手镯");
                dialog.Say("<特殊修理/@s_repair>");
                if (context.Api.HasItem(player, "玉水晶", 1))
                {
                    dialog.Say("<送玉水晶/@rw01>");
                }

                dialog.Say("<关闭/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "玉水晶", 1))
                {
                    context.Api.IncrementMValue(player, 8, 1);
                    context.Api.DelayGotoMilliseconds(player, call, 500, "@1");
                    dialog.Say("正在打磨玉水晶……");
                }

                return true;
            });
            npc.Page("@1", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 8) < 20)
                {
                    context.Api.DelayGotoMilliseconds(player, call, 500, "@rw01");
                    dialog.Say("正在打磨玉水晶…");
                    return true;
                }

                context.Api.SetMValue(player, 8, 0);
                if (context.Api.TakeItem(player, "玉水晶", 1)
                    && context.Api.GiveItem(player, "三眼手镯(晶)", 1))
                {
                    dialog.Say("　");
                    dialog.Say("把这<三眼手镯(晶)>交送给兽人古墓二层的〈小李〉");
                    dialog.Say("坐标：骷髅洞二层(192,233)");
                }

                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@buy", "请选择你要购买的手镯.", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "您出售哪种手镯?", "我们也处理手套.", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "你可以修理各种手镯,手套.", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterBlacksmithShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/铁匠铺-0159";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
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
                if (CanRefineSilver(context.Api, player))
                {
                    dialog.Say("<矿石冶炼/@rw01>");
                }

                dialog.Say("<关 闭/@exit>");
                return true;
            });
            npc.Page("@rw01", (context, player, call, dialog) =>
            {
                if (CanRefineSilver(context.Api, player))
                {
                    context.Api.TakeItemUpTo(player, "银矿", 40);
                    context.Api.TakeItemUpTo(player, "铁匠的工钱", 40);
                    context.Api.DelayGotoMilliseconds(player, call, 1000, "@lian1");
                    dialog.Say("　");
                    dialog.Say("银矿冶炼中……");
                    dialog.Say("□□□□□□□□□□□□□□□□□□□□□□□□□□□□");
                }

                return true;
            });
            for (var i = 1; i <= 14; i++)
            {
                var current = i;
                npc.Page("@lian" + current, (context, player, call, dialog) =>
                {
                    context.Api.DelayGotoMilliseconds(player, call, 1000, "@lian" + (current + 1));
                    dialog.Say("　");
                    dialog.Say("银矿冶炼中……");
                    dialog.Say(RefiningProgress(current));
                    return true;
                });
            }

            npc.Page("@lian15", (context, player, call, dialog) =>
            {
                context.Api.GiveItem(player, "纯银", 1);
                context.Api.SetFlag(player, 103, false);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@buy", "请挑选要购买的物品。", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "请放上去要卖的武器。", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "要修理武器吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "已经修好了。", "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static bool CanRefineSilver(ScriptApi api, TPlayObject player)
        {
            return api.CheckItemDuraEvaluation(player, "银矿", 10)
                && api.HasItem(player, "铁匠的工钱", 1);
        }

        private static string RefiningProgress(int step)
        {
            var filled = Math.Max(0, Math.Min(28, step * 2));
            return new string('█', filled) + new string('□', 28 - filled);
        }

        private static void RegisterMazeWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/石墓阵-D71650";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43 },
                goods: MarketShopCommon.WeaponGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 150));

            MarketShopCommon.RegisterWeaponPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterMazeArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/石墓阵-D71651";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: MarketShopCommon.ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 150));

            MarketShopCommon.RegisterArmorPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterMazeAccessoryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/石墓阵-D71652";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23, 24, 26, 20, 19, 21 },
                goods: MarketShopCommon.AccessoryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 150));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临，有什么事情吗？");
                dialog.Say("<购买/@buy>首饰");
                dialog.Say("<出售/@sell>首饰");
                dialog.Say("<修理/@repair>首饰");
                dialog.Say("<特殊修理/@s_repair>");
                if (context.Api.GetFlag(player, 107))
                {
                    dialog.Say("<有求必应/@rw01>");
                }

                dialog.Say("<关闭/@exit>");
                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@rw01",
                "　",
                "我急需一枚<降妖除魔戒指>，你能帮我找来吗？",
                "<我现在就去找/@exit>",
                "<我这里有一枚 拿去/@rw02>");
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "降妖除魔戒指", 1)
                    && context.Api.TakeItem(player, "降妖除魔戒指", 1)
                    && context.Api.GiveItem(player, "无字天书", 1))
                {
                    dialog.Say("　");
                    dialog.Say("谢谢你的戒指，我这有本<无字天书>，你把它带给比奇的〈书店老板〉");
                    dialog.Say("他能读出书里藏着的惊天秘密！");
                }

                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@buy", "要买首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "要卖首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "要修理首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "修理得还算不错。", "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterMazePotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/石墓阵-D71653";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: MarketShopCommon.FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 150));

            MarketShopCommon.RegisterPotionPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterZumaPavilionVendor(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/祖玛阁-D5063";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0, 3 },
                goods: new[]
                {
                    MarketShopCommon.Good("随机传送卷", 100, 3),
                    MarketShopCommon.Good("地牢逃脱卷", 100, 3),
                    MarketShopCommon.Good("强效金创药", 50, 5),
                    MarketShopCommon.Good("强效魔法药", 50, 5),
                    MarketShopCommon.Good("超级金创药", 50, 5),
                    MarketShopCommon.Good("超级魔法药", 50, 5)
                },
                services: NpcShopServices.Buy,
                priceRate: 150));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "你真厉害.....　竟然来到这儿.....",
                "我也是走到这里迷路了，只好在这里做生意...",
                "我不知道你能不能穿过这条路继续你的旅程.",
                "<买/@buy>　东西",
                "<退出/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "选好了要买的物品吗？", "<返回/@Main>");
        }

        private static void RegisterWandererShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/流浪汉-3";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: new[]
                {
                    MarketShopCommon.Good("火把", 100, 3),
                    MarketShopCommon.Good("随机传送卷", 100, 3),
                    MarketShopCommon.Good("地牢逃脱卷", 100, 3),
                    MarketShopCommon.Good("随机传送卷包", 100, 3),
                    MarketShopCommon.Good("地牢逃脱卷包", 100, 3),
                    MarketShopCommon.Good("护身符", 100, 3),
                    MarketShopCommon.Good("黄色药粉", 100, 3),
                    MarketShopCommon.Good("灰色药粉", 100, 3),
                    MarketShopCommon.Good("月卡", 200, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.SpecialRepair,
                priceRate: 20));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情吗？",
                "<买/@buy>东西",
                "<卖/@sell>东西",
                "<特修/@s_repair>勋章",
                "<月卡/@yueka>使用说明",
                "<关 闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@yueka",
                "　",
                "月卡使用说明",
                "35级以后必须使用月卡，否则将无法正常游戏",
                "月卡可以提前使用，但不能重复累计",
                "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "这里还有火把，随机传送卷，地牢逃脱卷等等.", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterLotteryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/盟重土城/彩票-3";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 3 },
                goods: new[]
                {
                    MarketShopCommon.Good("彩票", 500, 3),
                    MarketShopCommon.Good("商品", 50, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "彩票风靡世界，想一夜爆富吗？那就来买几张吧！",
                "一等奖奖金高达[<COLOR=clYellow 100万金币>]",
                "<买/@buy> 彩票",
                "<对话/@hua>",
                "<退出/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@hua",
                "　",
                "我的脚下有一条不知通往何处的秘密通道，你想去那里吗？",
                "虽然我们是朋友，但我也不能白帮忙啊，所以...",
                "<向通道移动/@bai>",
                "<向毒蛇山谷移动/@du>",
                "<返回/@main>");
            RegisterPaidTeleport(npc, "@bai", 1000, "D701", 105, 158, "向通道移动需要1000金币");
            RegisterPaidTeleport(npc, "@du", 1000, "2", 295, 62, "向毒蛇山谷移动需要1000金币");
        }

        private static void RegisterFootballPortal(ScriptRegistry registry)
        {
            var npc = registry.Npcs.For("Market_Def/盟重土城/足球-3");
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "还记得当年的 \"<COLOR=clYellow 飞火流星>\" 吗?",
                "<进入[玛法足球场]/@qiu>");
            RegisterMapTeleport(npc, "@qiu", "G003");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterFootballJudge(ScriptRegistry registry)
        {
            var npc = registry.Npcs.For("Market_Def/盟重土城/裁判-G003");
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "规则很简单，\"踢\" 进 \"球门\" 即可!!!",
                "<返回土城/@tu>");
            RegisterTeleport(npc, "@tu", "3", 330, 330);
        }

        private static void RegisterPaidTeleport(NpcFileRegistry npc, string pageKey, int gold, string mapName, int x, int y, string failMessage)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (context.Api.CheckGold(player, ">=", gold) && context.Api.TakeGold(player, gold) == gold)
                {
                    context.Api.Teleport(player, mapName, x, y);
                    return true;
                }

                context.Api.MessageBox(player, failMessage);
                return true;
            });
        }

        private static void RegisterMapTeleport(NpcFileRegistry npc, string pageKey, string mapName)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, mapName, 0, 0);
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
