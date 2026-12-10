using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/cang-yue-island-shops")]
    public sealed class CangYueIslandShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterBookShop(registry);
            RegisterArmorShop(registry);
            RegisterGroceryShop(registry);
            RegisterWeaponShop(registry);
            RegisterPotionShop(registry);
            RegisterAccessoryShop(registry);
        }

        private static void RegisterBookShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/苍月岛/书店-5";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 4 },
                goods: MarketShopCommon.BookGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterBookPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/苍月岛/布料店-5";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: MarketShopCommon.ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterArmorPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/苍月岛/杂货店-5";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: MarketShopCommon.GroceryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 20));

            MarketShopCommon.RegisterGroceryPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/苍月岛/武器店-5";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43 },
                goods: MarketShopCommon.WeaponGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            MarketShopCommon.RegisterWeaponPages(registry.Npcs.For(npcFileName));
        }

        private static void RegisterPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/苍月岛/药店-5";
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
            const string npcFileName = "Market_Def/苍月岛/首饰店-5";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23, 24, 26, 20, 19, 21 },
                goods: MarketShopCommon.AccessoryGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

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
    }
}
