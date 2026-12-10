using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/feng-mo-valley-shops")]
    public sealed class FengMoValleyShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterWeaponShop(registry);
            RegisterGroceryShop(registry);
            RegisterPotionShop(registry);
            RegisterArmorShop(registry);
            RegisterAccessoryShop(registry);
            RegisterRepairWarehouseShop(registry);
        }

        private static void RegisterWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔武器-4";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43 },
                goods: new[]
                {
                    Good("木剑", 10, 10),
                    Good("匕首", 10, 10),
                    Good("青铜剑", 10, 10),
                    Good("鹤嘴锄", 20, 10),
                    Good("短剑", 10, 10),
                    Good("铁剑", 10, 10),
                    Good("青铜斧", 10, 10)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterMain(npc, "欢迎光临。请问有什么事情帮忙吗？",
                ("买武器", "@buy"),
                ("卖武器", "@sell"),
                ("修理武器", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterTradePage(npc, "@buy", "请挑选要购买的物品。");
            RegisterTradePage(npc, "@sell", "请放上去要卖的武器。");
            RegisterTradePage(npc, "@repair", "要修理武器吗？");
            RegisterTradePage(npc, "~@repair", "已经修好了。");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔杂货匠-4";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: new[]
                {
                    Good("蜡烛", 20, 3),
                    Good("随机传送卷", 100, 3),
                    Good("地牢逃脱卷", 100, 3),
                    Good("随机传送卷包", 100, 3),
                    Good("地牢逃脱卷包", 100, 3),
                    Good("护身符", 100, 3),
                    Good("黄色药粉", 100, 3),
                    Good("灰色药粉", 100, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 20));

            var npc = registry.Npcs.For(npcFileName);
            RegisterMain(npc, "欢迎光临，有什么事情吗？",
                ("买东西", "@buy"),
                ("卖东西", "@sell"));
            RegisterTradePage(npc, "@buy", "需要购买什么东西？");
            RegisterTradePage(npc, "@sell", "这里还有蜡烛，随机传送卷，地牢逃脱卷等等。");
        }

        private static void RegisterPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔药剂师-b343";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: new[]
                {
                    Good("金创药(小量)", 100, 3),
                    Good("魔法药(小量)", 100, 3),
                    Good("金创药(中量)", 100, 3),
                    Good("魔法药(中量)", 100, 3),
                    Good("强效金创药", 500, 3),
                    Good("强效魔法药", 500, 3),
                    Good("金创药(小)包", 100, 3),
                    Good("魔法药(小)包", 100, 3),
                    Good("金创药(中)包", 300, 3),
                    Good("魔法药(中)包", 300, 3),
                    Good("超级金创药", 600, 3),
                    Good("超级魔法药", 600, 3),
                    Good("太阳水", 500, 3),
                    Good("强效太阳水", 200, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterMain(npc, "欢迎，在这里你可以买一些常见的药品。",
                ("买药品", "@buy"),
                ("卖药品", "@sell"));
            RegisterTradePage(npc, "@buy", "你想买点什么药品？");
            RegisterTradePage(npc, "@sell", "给我看看你的东西。");
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔布衣-B345";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: new[]
                {
                    Good("轻型盔甲(男)", 10, 10),
                    Good("轻型盔甲(女)", 10, 10),
                    Good("重盔甲(男)", 20, 10),
                    Good("重盔甲(女)", 20, 10),
                    Good("魔法长袍(男)", 20, 10),
                    Good("魔法长袍(女)", 20, 10),
                    Good("灵魂战衣(男)", 20, 10),
                    Good("灵魂战衣(女)", 20, 10)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterMain(npc, "欢迎光临，有什么事情需要我帮忙吗？",
                ("买衣服", "@buy"),
                ("卖衣服", "@sell"),
                ("修复衣服", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterTradePage(npc, "@buy", "要购买什么吗？");
            RegisterTradePage(npc, "@sell", "请放上去要卖的衣服，我给估价。", "头盔和帽子也收购，", "最好在这儿一起卖吧。");
            RegisterTradePage(npc, "@repair", "可以修复衣服，头盔，帽子。");
            RegisterTradePage(npc, "~@repair", "修得还算不错。");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterAccessoryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔首饰-B344";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23, 24, 26, 20, 19, 21 },
                goods: new[]
                {
                    Good("金项链", 10, 10),
                    Good("传统项链", 10, 10),
                    Good("黑檀项链", 10, 10),
                    Good("黄色水晶项链", 10, 10),
                    Good("黑色水晶项链", 10, 10),
                    Good("小手镯", 10, 10),
                    Good("银手镯", 10, 10),
                    Good("铁手镯", 10, 10),
                    Good("钢手镯", 10, 10),
                    Good("古铜戒指", 10, 10),
                    Good("六角戒指", 10, 10),
                    Good("玻璃戒指", 10, 10),
                    Good("牛角戒指", 10, 10)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterMain(npc, "欢迎光临，有什么事情吗？",
                ("购买首饰", "@buy"),
                ("出售首饰", "@sell"),
                ("修理首饰", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterTradePage(npc, "@buy", "要买首饰吗？");
            RegisterTradePage(npc, "@sell", "要卖首饰吗？");
            RegisterTradePage(npc, "@repair", "要修理首饰吗？");
            RegisterTradePage(npc, "~@repair", "修理得还算不错。");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterRepairWarehouseShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/封魔谷/恶魔修理师-d2008";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 19, 20, 21, 22, 23, 24, 25, 26, 30, 5, 6, 15, 0 },
                goods: new[]
                {
                    Good("金创药(小量)", 10, 3),
                    Good("魔法药(小量)", 10, 3),
                    Good("金创药(中量)", 10, 3),
                    Good("魔法药(中量)", 10, 3),
                    Good("强效金创药", 10, 3),
                    Good("强效魔法药", 10, 3),
                    Good("金创药(小)包", 10, 3),
                    Good("魔法药(小)包", 10, 3),
                    Good("金创药(中)包", 10, 3),
                    Good("魔法药(中)包", 10, 3),
                    Good("超级金创药", 80, 3),
                    Good("超级魔法药", 80, 3),
                    Good("太阳水", 50, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair | NpcShopServices.Storage | NpcShopServices.BuyBack,
                priceRate: 100));

            StorageExchangeShopPages.RegisterStorageExchangePages(
                registry,
                npcFileName,
                new[]
                {
                    "???怎么，看见我很奇怪么？我生前可是个大慈善家。",
                    "要什么东西，自己看吧！也可以把你的东西卖给我！",
                    "我会尽我的全力去帮助你的！"
                },
                includeTradePages: true,
                includePotionBind: false);
        }

        private static void RegisterShop(ScriptRegistry registry, string npcFileName, NpcShopDefinition definition)
        {
            registry.RegisterNpcShop(definition);
            registry.Npcs.For(npcFileName).Page("@exit", (context, player, call, dialog) => true);
        }

        private static void RegisterMain(NpcFileRegistry npc, string greeting, params (string Text, string PageKey)[] buttons)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say(greeting);
                for (var i = 0; i < buttons.Length; i++)
                {
                    dialog.Button(buttons[i].Text, buttons[i].PageKey);
                }

                dialog.Close();
                return true;
            });
        }

        private static void RegisterTradePage(NpcFileRegistry npc, string pageKey, params string[] lines)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                dialog.Say(lines);
                dialog.Button("返回", "@main");
                return true;
            });
        }

        private static void RegisterEmptyCommandPage(NpcFileRegistry npc, string pageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) => true);
        }

        private static NpcShopGoodDefinition Good(string itemName, ushort count, int refillTimeMinutes)
        {
            return new NpcShopGoodDefinition(itemName, count, refillTimeMinutes);
        }
    }
}
