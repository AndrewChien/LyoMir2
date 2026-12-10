using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/huan-jing-shadow-path-shops")]
    public sealed class HuanJingShadowPathShops : IScriptModule
    {
        private const string TreasureNameList = "QuestDiary/藏宝阁名单.txt";

        public void Register(ScriptRegistry registry)
        {
            RegisterVendor(registry, "Market_Def/幻境-影之道/幻境_幻境小贩-H003", includeMazeWarning: true);
            RegisterVendor(registry, "Market_Def/幻境-影之道/幻境_幻境小贩-H007", includeMazeWarning: true);
            RegisterVendor(registry, "Market_Def/幻境-影之道/影之道_幻境小贩-H203", includeMazeWarning: false);
            RegisterGuide(registry.Npcs.For("Market_Def/幻境-影之道/幻境_幻境向导-H003"));
            RegisterShadowPath(registry.Npcs.For("Market_Def/幻境-影之道/影传送-h001"));
        }

        private static void RegisterVendor(ScriptRegistry registry, string npcFileName, bool includeMazeWarning)
        {
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: new[] { 5, 6, 43, 10, 11, 15, 0, 42, 25, 3, 19, 20, 21, 22, 23, 24, 26, 0 },
                goods: VendorGoods(),
                services: NpcShopServices.Buy | NpcShopServices.Sell | NpcShopServices.Repair | NpcShopServices.SpecialRepair,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            if (includeMazeWarning)
            {
                MarketShopCommon.RegisterRawPage(npc, "@main",
                    "你竟然能跑到这里来？",
                    "看在你这么卖命的份上，我就帮助你一下。",
                    "顺便告诉你一下，一旦进入幻境迷宫，就再也不能回头了！",
                    "<买/@buy>",
                    "<卖/@sell>",
                    "<修理/@repair>",
                    "<特殊修理/@s_repair>",
                    "<退出/@exit>");
            }
            else
            {
                MarketShopCommon.RegisterRawPage(npc, "@main",
                    "你竟然能跑到这里来？",
                    "看在你这么卖命的份上，我就帮助你一下。",
                    "<买/@buy>",
                    "<卖/@sell>",
                    "<修理/@repair>",
                    "<特殊修理/@s_repair>",
                    "<退出/@exit>");
            }

            MarketShopCommon.RegisterRawPage(npc, "@buy", "您想买些什么?", "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@sell", "给我您要卖的物品.", "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@repair", "您要修理吗?", "我可是个万能工匠哦！", "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "~@repair", "怎么样，修好了吧？看起来比新的还值钱！", "<返回/@main>");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
        }

        private static void RegisterGuide(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "能来到这里，说明你有足够的实力进入下一层。",
                "你现在还想去吗？",
                "<去/@a1>幻境四层",
                "<不去/@exit>");

            npc.Page("@a1", (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, "H004", 12, 27);
                return true;
            });
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterShadowPath(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "沙巴克藏宝阁藏宝无数，必须穿越危险的影之道才可进入",
                "这个地方不是随便就可以进入的",
                "想去探险吗？",
                "沙巴克成员每人每天可免费进入一次",
                "<沙巴克成员进入影之道/@goying>      <付费50元宝进入/@goying2>",
                "<关闭/@exit>");

            npc.Page("@goying", (context, player, call, dialog) =>
            {
                if (context.Api.CheckNameList(player, TreasureNameList))
                {
                    context.Api.MessageBox(player, "你今天已经进入过一次");
                    return true;
                }

                if (!context.Api.IsCastleGuild(player, 0))
                {
                    context.Api.MessageBox(player, "你非沙巴克成员");
                    return true;
                }

                context.Api.AddNameList(player, TreasureNameList);
                context.Api.Teleport(player, "h201", 18, 98);
                return true;
            });

            npc.Page("@goying2", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGameGold(player, ">", 49) || context.Api.TakeGameGold(player, 50) != 50)
                {
                    context.Api.MessageBox(player, "付费50元宝才能进入");
                    return true;
                }

                context.Api.Teleport(player, "h201", 18, 98);
                return true;
            });
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static NpcShopGoodDefinition[] VendorGoods()
        {
            return new[]
            {
                MarketShopCommon.Good("金创药(中量)", 10, 3),
                MarketShopCommon.Good("魔法药(中量)", 10, 3),
                MarketShopCommon.Good("强效金创药", 100, 3),
                MarketShopCommon.Good("强效魔法药", 100, 3),
                MarketShopCommon.Good("金创药(中)包", 10, 3),
                MarketShopCommon.Good("魔法药(中)包", 10, 3),
                MarketShopCommon.Good("超级金创药", 100, 3),
                MarketShopCommon.Good("超级魔法药", 100, 3),
                MarketShopCommon.Good("地牢逃脱卷", 100, 3),
                MarketShopCommon.Good("随机传送卷", 100, 3),
                MarketShopCommon.Good("护身符", 100, 3),
                MarketShopCommon.Good("灰色药粉", 100, 3),
                MarketShopCommon.Good("黄色药粉", 100, 3)
            };
        }
    }
}
