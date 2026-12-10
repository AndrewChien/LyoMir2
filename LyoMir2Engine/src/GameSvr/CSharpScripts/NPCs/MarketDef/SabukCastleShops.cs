using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/sabuk-castle-shops")]
    public sealed class SabukCastleShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterGroceryShop(registry);
            RegisterArmorShop(registry);
            RegisterWeaponShop(registry);
            RegisterPotionShop(registry);
            RegisterRingShop(registry);
            RegisterBraceletShop(registry);
            RegisterNecklaceShop(registry);
        }

        private static void RegisterGroceryShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/小贩-3";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 30, 3, 25 },
                goods: new[]
                {
                    Good("蜡烛", 20, 10),
                    Good("干肉", 20, 10),
                    Good("随机传送卷", 20, 10),
                    Good("地牢逃脱卷", 20, 10),
                    Good("行会回城卷", 20, 10),
                    Good("随机传送卷包", 20, 10),
                    Good("地牢逃脱卷包", 20, 10),
                    Good("护身符", 50, 3),
                    Good("黄色药粉", 20, 3),
                    Good("灰色药粉", 20, 3)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 20));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有很多实用的卷轴,请您挑选.",
                ("买东西", "@buy"),
                ("卖东西", "@sell"));
            RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "这里还有蜡烛，随机传送卷，地牢逃脱卷等等.", "<返 回/@Main>");
        }

        private static void RegisterArmorShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/布衣店-0155";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 10, 11, 15 },
                goods: ArmorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多漂亮的衣服,请您挑选.",
                ("买衣服", "@buy"),
                ("卖衣服", "@sell"),
                ("修复衣服", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterRawPage(npc, "@buy", "要购买什么吗？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "请放上去要卖的衣服，我给估价。", "头盔和帽子也收购，", "最好在这儿一起卖吧。", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "可以修复衣服，头盔，帽子。", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "修得还算不错。", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterWeaponShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/武器铺-0151";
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
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多便宜锋利的剑,请您挑选.",
                ("买武器", "@buy"),
                ("卖武器", "@sell"),
                ("修理武器", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterRawPage(npc, "@buy", "请挑选要购买的物品。", "<返 回/@main>");
            RegisterRawPage(npc, "@sell", "请放上去要卖的武器。", "<返 回/@main>");
            RegisterRawPage(npc, "@repair", "要修理武器吗？", "<返 回/@main>");
            RegisterRawPage(npc, "~@repair", "已经修好了。", "<返 回/@main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterPotionShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/药店-0153";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 0 },
                goods: FullPotionGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多药水,请您挑选.",
                ("买药品", "@buy"),
                ("卖药品", "@sell"));
            RegisterRawPage(npc, "@buy", "你想买点什么药品？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "给我看看你的东西。", "<返 回/@Main>");
        }

        private static void RegisterRingShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/戒指店-0154";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 22, 23 },
                goods: RingGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多漂亮的戒指,请您挑选.",
                ("购买戒指", "@buy"),
                ("出售戒指", "@sell"),
                ("修理戒指", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterRawPage(npc, "@buy", "要买戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "@sell", "要卖戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "@repair", "要修理戒指吗？", "<返 回/@main>");
            RegisterRawPage(npc, "~@repair", "修理得还算不错。", "<返 回/@main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterBraceletShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/手镯店-0154";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 24, 26 },
                goods: BraceletGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多漂亮的手镯,请您挑选.",
                ("购买手镯", "@buy"),
                ("出售手镯", "@sell"),
                ("修理手镯", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterRawPage(npc, "@buy", "请选择你要购买的手镯.", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "您出售哪种手镯?", "我们也处理手套.", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "你可以修理各种手镯,手套.", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterNecklaceShop(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/项链店-0154";
            RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 20, 19, 21 },
                goods: NecklaceGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            RegisterCastleMain(npc,
                "欢迎, 您想要些什么?",
                "我们这里有许多漂亮的项链,请您挑选.",
                ("购买项链", "@buy"),
                ("出售项链", "@sell"),
                ("修理项链", "@repair"),
                ("特殊修理", "@s_repair"));
            RegisterRawPage(npc, "@buy", "您要买项链吗?", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "您出售哪种项链?", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "您要修理项链吗?", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "看上去修好了.", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterCastleMain(NpcFileRegistry npc, string greeting, string itemLine, params (string Text, string PageKey)[] buttons)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say(greeting);
                dialog.Say(itemLine);
                dialog.Say("根据这个城堡的主人「<$LORD>」的命令,");
                dialog.Say("我们特别对[<$OWNERGUILD>]行会的成员提供20%的折扣");
                for (var i = 0; i < buttons.Length; i++)
                {
                    dialog.Button(buttons[i].Text, buttons[i].PageKey);
                }

                dialog.Close();
                return true;
            });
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

        private static NpcShopGoodDefinition[] ArmorGoods()
        {
            return new[]
            {
                Good("轻型盔甲(男)", 10, 10),
                Good("轻型盔甲(女)", 10, 10),
                Good("重盔甲(男)", 20, 10),
                Good("重盔甲(女)", 20, 10),
                Good("魔法长袍(男)", 20, 10),
                Good("魔法长袍(女)", 20, 10),
                Good("灵魂战衣(男)", 20, 10),
                Good("灵魂战衣(女)", 20, 10)
            };
        }

        private static NpcShopGoodDefinition[] FullPotionGoods()
        {
            return new[]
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
            };
        }

        private static NpcShopGoodDefinition[] RingGoods()
        {
            return new[]
            {
                Good("古铜戒指", 10, 10),
                Good("六角戒指", 10, 10),
                Good("玻璃戒指", 10, 10),
                Good("牛角戒指", 10, 10)
            };
        }

        private static NpcShopGoodDefinition[] BraceletGoods()
        {
            return new[]
            {
                Good("小手镯", 10, 3),
                Good("银手镯", 10, 3),
                Good("铁手镯", 10, 3),
                Good("钢手镯", 10, 3)
            };
        }

        private static NpcShopGoodDefinition[] NecklaceGoods()
        {
            return new[]
            {
                Good("金项链", 10, 10),
                Good("传统项链", 10, 10),
                Good("黑檀项链", 10, 10),
                Good("黄色水晶项链", 10, 10),
                Good("黑色水晶项链", 10, 10)
            };
        }

        private static NpcShopGoodDefinition Good(string itemName, ushort count, int refillTimeMinutes)
        {
            return new NpcShopGoodDefinition(itemName, count, refillTimeMinutes);
        }
    }
}
