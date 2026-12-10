using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    internal static class StorageExchangeShopPages
    {
        public static void RegisterStorageExchangePages(
            ScriptRegistry registry,
            string npcFileName,
            string[] mainLines,
            bool includeTradePages,
            bool includePotionBind)
        {
            var npc = registry.Npcs.For(npcFileName);
            RegisterMainPage(npc, mainLines, includeTradePages);
            RegisterStoragePages(npc, includePotionBind);

            if (includeTradePages)
            {
                MarketShopCommon.RegisterRawPage(npc, "@buy", "你需要什么物品？", "<返 回/@Main>");
                MarketShopCommon.RegisterRawPage(npc, "@sell", "给我看看你的东西，我会给你一个估价……", "所以如果你不是急需的话在这里卖掉算了。", "<返 回/@Main>");
                MarketShopCommon.RegisterEmptyCommandPage(npc, "@s_repair");
            }
        }

        private static void RegisterMainPage(NpcFileRegistry npc, string[] mainLines, bool includeTradePages)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say(mainLines);
                if (includeTradePages)
                {
                    dialog.Say("<买/@buy> 东西");
                    dialog.Say("<卖/@sell> 东西");
                    dialog.Say("<特殊修理/@s_repair>");
                    dialog.Say("<使用仓库/@cangku>");
                    dialog.Say("<离开/@exit>");
                }
                else
                {
                    dialog.Say("<保管/@storage>东西");
                    dialog.Say("<找回/@getback>东西");
                    dialog.Say("<捆/@mbind>金条和各种卷轴、药品");
                    dialog.Say("<关 闭/@exit>");
                }

                return true;
            });
        }

        private static void RegisterStoragePages(NpcFileRegistry npc, bool includePotionBind)
        {
            MarketShopCommon.RegisterRawPage(npc, "@cangku",
                "需要帮什么忙吗？",
                "目前不收保管费，请多利用。",
                "<保管/@storage>东西",
                "<找回/@getback>东西",
                includePotionBind ? "<捆/@mbind>金条和各种卷轴、药品" : "<捆/@mbind>金条和各种卷轴",
                "<关 闭/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "@storage", "需要保管什么东西？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@getback", "请看目录决定找什么东西。", "<返 回/@Main>");

            npc.Page("@mbind", (context, player, call, dialog) =>
            {
                dialog.Say(includePotionBind ? "我这里专门帮人保管东西" : "你知道我是什么人吗？");
                dialog.Say(includePotionBind ? "你需要在我这里存放点什么东西吗？" : "我做的是这样的事情...");
                if (!includePotionBind)
                {
                    dialog.Say("你要试一下吗？有什么要拜托的就说吧");
                }

                dialog.Say("用金币<交换/@changeGold>金条");
                dialog.Say("用金条<交换/@changeMoney>金砖");
                dialog.Say("<捆/@z_bind>卷轴");
                if (includePotionBind)
                {
                    dialog.Say("<捆/@h_bind>药品");
                }

                dialog.Say("<离 开/@exit>");
                return true;
            });

            RegisterGoldExchange(npc);
            RegisterScrollBind(npc);
            if (includePotionBind)
            {
                RegisterPotionBind(npc);
            }
        }

        private static void RegisterGoldExchange(NpcFileRegistry npc)
        {
            npc.Page("@changeGold", (context, player, call, dialog) =>
            {
                if (context.Api.CheckGold(player, ">=", 1002000)
                    && context.Api.TakeGold(player, 1002000) == 1002000
                    && context.Api.GiveItem(player, "金条", 1))
                {
                    context.Api.MessageBox(player, "金条已经为你换好了");
                    return true;
                }

                context.Api.MessageBox(player, "交换失败");
                return true;
            });

            npc.Page("@changeMoney", (context, player, call, dialog) =>
            {
                if (context.Api.HasItem(player, "金条", 5)
                    && context.Api.CheckGold(player, ">=", 2000)
                    && context.Api.TakeItem(player, "金条", 5)
                    && context.Api.TakeGold(player, 2000) == 2000
                    && context.Api.GiveItem(player, "金砖", 1))
                {
                    context.Api.MessageBox(player, "金砖已经为你换好了");
                    return true;
                }

                context.Api.MessageBox(player, "交换失败");
                return true;
            });
        }

        private static void RegisterScrollBind(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@z_bind",
                "<捆/@zum_bind1>地牢逃脱卷",
                "<捆/@zum_bind2>随机传送卷",
                "<捆/@zum_bind3>回城卷",
                "<捆/@zum_bind4>行会回城卷",
                "<返 回/@Mbind>");

            RegisterBindRecipe(npc, "@zum_bind1", "地牢逃脱卷", "地牢逃脱卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind2", "随机传送卷", "随机传送卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind3", "回城卷", "回城卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind4", "行会回城卷", "行会回城卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind1_1", "地牢逃脱卷", "地牢逃脱卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind2_1", "随机传送卷", "随机传送卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind3_1", "回城卷", "回城卷包", "@z_bind");
            RegisterBindRecipe(npc, "@zum_bind4_1", "行会回城卷", "行会回城卷包", "@z_bind");
        }

        private static void RegisterPotionBind(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@h_bind",
                "<捆/@xh_bind> 金创药(小量)",
                "<捆/@xm_bind> 魔法药(小量)",
                "<捆/@zh_bind> 金创药(中量)",
                "<捆/@zm_bind> 魔法药(中量)",
                "<捆/@qh_bind> 强效金创药",
                "<捆/@qm_bind> 强效魔法药",
                "<返回/@Mbind>");
            MarketShopCommon.RegisterRawPage(npc, "@H_@BIND",
                "<捆/@XH_@BIND> 金创药(小量)",
                "<捆/@XM_@BIND> 魔法药(小量)",
                "<捆/@ZH_@BIND> 金创药(中量)",
                "<捆/@ZM_@BIND> 魔法药(中量)",
                "<捆/@QH_@BIND> 强效金创药",
                "<捆/@QM_@BIND> 强效魔法药",
                "<返回/@Mbind>");

            RegisterBindRecipe(npc, "@xh_bind", "金创药(小量)", "金创药(小)包", "@h_bind", true);
            RegisterBindRecipe(npc, "@xm_bind", "魔法药(小量)", "魔法药(小)包", "@h_bind", true);
            RegisterBindRecipe(npc, "@zh_bind", "金创药(中量)", "金创药(中)包", "@h_bind", true);
            RegisterBindRecipe(npc, "@zm_bind", "魔法药(中量)", "魔法药(中)包", "@h_bind", true);
            RegisterBindRecipe(npc, "@qh_bind", "强效金创药", "超级金创药", "@h_bind", true);
            RegisterBindRecipe(npc, "@qm_bind", "强效魔法药", "超级魔法药", "@h_bind", true);
            RegisterBindRecipe(npc, "@XH_@BIND", "金创药(小量)", "金创药(小)包", "@H_@BIND", true);
            RegisterBindRecipe(npc, "@XM_@BIND", "魔法药(小量)", "魔法药(小)包", "@H_@BIND", true);
            RegisterBindRecipe(npc, "@ZH_@BIND", "金创药(中量)", "金创药(中)包", "@H_@BIND", true);
            RegisterBindRecipe(npc, "@ZM_@BIND", "魔法药(中量)", "魔法药(中)包", "@H_@BIND", true);
            RegisterBindRecipe(npc, "@QH_@BIND", "强效金创药", "超级金创药", "@H_@BIND", true);
            RegisterBindRecipe(npc, "@QM_@BIND", "强效魔法药", "超级魔法药", "@H_@BIND", true);
        }

        private static void RegisterBindRecipe(NpcFileRegistry npc, string pageKey, string sourceItemName, string outputItemName, string continuePage, bool potion = false)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.HasItem(player, sourceItemName, 6))
                {
                    dialog.Say(potion ? "你都没有要捆的药水，还捆什么？" : "你都没有可以捆的卷书，还捆什么?");
                    dialog.Say(potion ? "等准备好药水之后，再来找我吧.." : "等准备好之后，再来找我吧..");
                    dialog.Say("<离 开/@exit>");
                    return true;
                }

                if (!context.Api.CheckGold(player, ">=", 100))
                {
                    dialog.Say("你都没有钱捆东西，");
                    dialog.Say("还捆什么?");
                    dialog.Say("快走吧....");
                    dialog.Say("<离 开/@exit>");
                    return true;
                }

                if (!context.Api.TakeItem(player, sourceItemName, 6)
                    || context.Api.TakeGold(player, 100) != 100
                    || !context.Api.GiveItem(player, outputItemName, 1))
                {
                    dialog.Say("交换失败");
                    dialog.Say("<离 开/@exit>");
                    return true;
                }

                dialog.Say("已经捆好了... 我的技术不错吧..");
                dialog.Say(potion ? "还有要捆的就拿给我吧.." : "以后还有要捆的，就来找我吧..");
                dialog.Say($"<继续捆/{continuePage}>");
                dialog.Say("<离 开/@exit>");
                return true;
            });
        }
    }
}
