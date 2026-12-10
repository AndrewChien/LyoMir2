using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/bai-ri-men-shops")]
    public sealed class BaiRiMenShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterAllPurposeShop(registry);
            RegisterWarehouseExchangeShop(registry);
            RegisterBookShop(registry);
            RegisterArmorShop(registry);
            RegisterGroceryShop(registry);
            RegisterPotionShop(registry);
            RegisterAccessoryShop(registry);
            RegisterWeaponShop(registry);
        }

        private static void RegisterAllPurposeShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/万能-12";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 19, 20, 21, 22, 23, 24, 25, 26, 30, 5, 6, 15, 0 },
                goods: new[]
                {
                    MarketShopCommon.Good("金创药(小量)", 10, 3),
                    MarketShopCommon.Good("魔法药(小量)", 10, 3),
                    MarketShopCommon.Good("金创药(中量)", 10, 3),
                    MarketShopCommon.Good("魔法药(中量)", 10, 3),
                    MarketShopCommon.Good("强效金创药", 10, 3),
                    MarketShopCommon.Good("强效魔法药", 10, 3),
                    MarketShopCommon.Good("金创药(小)包", 10, 3),
                    MarketShopCommon.Good("魔法药(小)包", 10, 3),
                    MarketShopCommon.Good("金创药(中)包", 10, 3),
                    MarketShopCommon.Good("魔法药(中)包", 10, 3),
                    MarketShopCommon.Good("超级金创药", 80, 3),
                    MarketShopCommon.Good("超级魔法药", 80, 3),
                    MarketShopCommon.Good("太阳水", 50, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "你竟然能跑到这里来真是不简单",
                "看来消灭赤月恶魔指日可待拉，我真是太高兴了 ！",
                "你需要什么帮助？",
                "<买/@buy> 东西",
                "<卖/@sell> 东西",
                "<修理/@repair>",
                "<离开/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "你需要什么物品？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "给我看看你的东西，我会给你一个估价……", "所以如果你不是急需的话在这里卖掉算了。", "<返 回/@Main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@repair");
        }

        private static void RegisterBookShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/书店-1004";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 4 },
                goods: MarketShopCommon.BookGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterBookPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterWarehouseExchangeShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/万能-D1004";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 19, 20, 21, 22, 23, 24, 25, 26, 30, 5, 6, 15, 0 },
                goods: MarketShopCommon.FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair | NpcShopServices.Storage | NpcShopServices.BuyBack,
                priceRate: 100));

            StorageExchangeShopPages.RegisterStorageExchangePages(
                registry,
                npcFileName,
                new[]
                {
                    "你竟然能跑到这里来真是不简单",
                    "看来消灭赤月恶魔指日可待拉，我真是太高兴了 ！",
                    "你需要什么帮助？"
                },
                includeTradePages: true,
                includePotionBind: false);
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/服装-1003";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: MarketShopCommon.ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 200));

            MarketShopCommon.RegisterArmorPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/杂货-1007";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: MarketShopCommon.GroceryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 20));

            MarketShopCommon.RegisterGroceryPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/药店-1006";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: MarketShopCommon.FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            MarketShopCommon.RegisterPotionPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterAccessoryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/首饰-1005";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23, 24, 26, 20, 19, 21 },
                goods: MarketShopCommon.AccessoryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 200));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情吗？",
                "<购买/@buy>首饰",
                "<出售/@sell>首饰",
                "<修理/@repair>首饰",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@buy", "要买首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "要卖首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "要修理首饰吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "修理得还算不错。", "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/白日门/武器-1001";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43 },
                goods: MarketShopCommon.WeaponGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 200));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("欢迎光临。请问有什么事情帮忙吗？");
                dialog.Say("<买/@buy>武器");
                dialog.Say("<卖/@sell>武器");
                dialog.Say("<修理/@repair>武器");
                dialog.Say("<特殊修理/@s_repair>");
                if (context.Api.HasItem(player, "战神油", 1))
                {
                    dialog.Say("<送战神油/@rw02>");
                }

                dialog.Say("<关 闭/@exit>");
                return true;
            });
            npc.Page("@rw02", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "战神油", 1)
                    && context.Api.TakeItem(player, "战神油", 1)
                    && context.Api.GiveItem(player, "牢犯匕首", 1))
                {
                    dialog.Say("　");
                    dialog.Say("将这把锋利的<牢犯匕首>交给封魔谷的〈监狱牢头〉");
                }

                return true;
            });
            MarketShopCommon.RegisterRawPage(npc, "@buy", "请挑选要购买的物品。", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "请放上去要卖的武器。", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "要修理武器吗？", "<返 回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "已经修好了。", "<返 回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }
    }
}
