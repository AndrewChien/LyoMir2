using GameSvr.Scripting;
using SystemModule;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/sabuk-blacksmith-pages")]
    public sealed class SabukBlacksmithPages : IScriptModule
    {
        private const string NpcFileName = "Market_Def/沙巴克铁匠-3";
        private const int WeaponSlot = Grobal2.U_WEAPON;

        public void Register(ScriptRegistry registry)
        {
            MarketShopCommon.RegisterShop(registry, NpcFileName, new NpcShopDefinition(
                npcFileName: NpcFileName,
                types: Array.Empty<ItemType>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.UpgradeNow | NpcShopServices.GetBackUpgrade,
                priceRate: 100));

            var npc = registry.Npcs.For(NpcFileName);
            RegisterIntroPages(npc);
            RegisterInstantUpgradePages(npc);
            RegisterNativeUpgradePages(npc);
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@upgradenow");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@getbackupgnow");
            npc.Page("@tuichu", (context, player, call, dialog) =>
            {
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void RegisterIntroPages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "为大家服务是我的荣幸",
                "所以我从遥远的<沙巴克>搬到了这里...　",
                "<开始武器升级/@upgrade>",
                "<取回升级武器/@getbackupgnow>　",
                "<听更多的歌/@ge>　",
                "<离 开/@tuichu>");

            MarketShopCommon.RegisterRawPage(npc, "@ge",
                "　",
                "如果你能支付我3万金币，我会考虑告诉你一些秘密　",
                "<支付3万金币/@3wan>　",
                "<返 回/@main>");

            npc.Page("@3wan", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGold(player, ">=", 30000))
                {
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.MessageBox(player, "没有钱我是不会透漏半点秘密给你的");
                    return true;
                }

                context.Api.TakeGold(player, 30000);
                dialog.Say("其实我还有更高级的炼武器方法：[<免费升级，无须元宝>]");
                dialog.Say("1、一秒钟就可以完成升级，短时内就可打造出一把高属性武器");
                dialog.Say("2、即使升级失败，武器也<不会破碎>");
                dialog.Say("3、突破最高７点限制，最高升级点数可达<１０点>　");
                dialog.Say("升级条件：每次升级消耗1张<COLOR=clFuchsia 灵符>　");
                dialog.Say("<[开始升级]/@start_levelup>                   <[放弃升级]/@exit>");
                return true;
            });
        }

        private static void RegisterInstantUpgradePages(NpcFileRegistry npc)
        {
            npc.Page("@start_levelup", (context, player, call, dialog) =>
            {
                if (!context.Api.HasEquippedItem(player, WeaponSlot))
                {
                    dialog.Say("你的手上没拿任何武器　");
                    dialog.Say("<返 回/@main>");
                    return true;
                }

                var weaponName = GetWeaponName(player);

                dialog.Say("　");
                dialog.Say("你要给你手中的「" + weaponName + "」升级哪种属性呢？");
                dialog.Say("由于还处于研究阶段，成功率有点低，你要必须要有足够的运气！");
                dialog.Say("不过，即使失败了武器也不会破碎！　");
                dialog.Say("╔┄┄┄┄╦┄┄┄┄╦┄┄┄┄╗");
                dialog.Say("┆<升级攻击/@gjgj>┆<升级魔法/@mo>┆<升级道术/@dao>┆");
                dialog.Say("╚┄┄┄┄╩┄┄┄┄╩┄┄┄┄╝");
                return true;
            });

            RegisterInstantUpgrade(npc, "@gjgj", 0, "攻击");
            RegisterInstantUpgrade(npc, "@mo", 1, "魔法");
            RegisterInstantUpgrade(npc, "@dao", 2, "道术");

            npc.Page("@Upmiss", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "升级需要消耗1张灵符　");
                return true;
            });
        }

        private static void RegisterInstantUpgrade(NpcFileRegistry npc, string pageKey, int valueIndex, string attributeName)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (context.Api.GetEquippedItemValue(player, WeaponSlot, valueIndex) > 9)
                {
                    context.Api.MessageBox(player, "您的武器" + attributeName + "属性已经已超过10点，不能再进行提升");
                    return true;
                }

                if (!context.Api.CheckGameGird(player, ">", 0))
                {
                    dialog.Goto("@Upmiss");
                    return true;
                }

                context.Api.TakeGameGird(player, 1);
                if (!context.Api.HasEquippedItem(player, WeaponSlot))
                {
                    context.Api.LocalMessage(player, "你身上没有戴指定物品!!!", MsgColor.Red, MsgType.Hint);
                    dialog.Goto("@start_levelup");
                    return true;
                }

                if (context.Api.RollChance(11, 1000))
                {
                    context.Api.IncrementEquippedItemValue(player, WeaponSlot, valueIndex);
                    context.Api.LocalMessage(player, "装备升级成功", MsgColor.Green, MsgType.Hint);
                }
                else
                {
                    context.Api.LocalMessage(player, "装备升级未成功!!!", MsgColor.Red, MsgType.Hint);
                }

                dialog.Goto("@start_levelup");
                return true;
            });
        }

        private static void RegisterNativeUpgradePages(NpcFileRegistry npc)
        {
            npc.Page("@upgrade", (context, player, call, dialog) =>
            {
                dialog.Say("你像是想要升级你的武器。给我看你的武器，");
                dialog.Say("升级价格是" + (M2Share.g_Config?.nUpgradeWeaponPrice ?? 0) + "金币。");
                dialog.Say("修炼这个武器需要原料<黑铁矿石>，<饰品>，<武器>和<金币>");
                dialog.Say("每把武器最多可以修炼7点，超过7点必碎无疑！");
                dialog.Say("你确定将你的武器放入修炼系统吗？　");
                dialog.Say("<确认修炼/@confirmupgrade>　");
                dialog.Say("<取 消/@main>");
                return true;
            });

            npc.Page("@confirmupgrade", (context, player, call, dialog) =>
            {
                if (!context.Api.HasEquippedItem(player, WeaponSlot))
                {
                    dialog.Say("你的手上没拿任何武器　");
                    dialog.Say("<返 回/@main>");
                    return true;
                }

                var weaponName = GetWeaponName(player);

                dialog.Say("你当前想要修炼的是你手中的那把「" + weaponName + "」吗？");
                dialog.Say("我想从你的包里取得更多的饰品和黑铁矿石。");
                dialog.Say("如果你有重要的物品，在你寄存在仓库后请回来。　");
                dialog.Say("<请求修炼/@upgradenow>「" + weaponName + "」　");
                dialog.Say("<在安排好以后再回来/@exit>");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "~@upgradenow_ok",
                "请--<十分钟后>--再回来。　",
                "我会把它弄得像新的一样，　",
                "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@upgradenow_ing",
                "我们工作的规则是一个人只能进行一个项目。",
                "请下次再来...　",
                "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@upgradenow_fail",
                "材料不够。请你下次来的时候，",
                "准备好所有的矿石，武器和饰品。　",
                "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@getbackupgnow_ok",
                "就这样了，我尽我最大努力精炼了你的武器，结果是否<成功>",
                "只有在你使用过一次后才知道，出去试试吧。　",
                "<退 出/@exit>");
            MarketShopCommon.RegisterRawPage(npc, "~@getbackupgnow_ing",
                "这个工作正忙着呢，请稍等片刻...　",
                "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@getbackupgnow_fail",
                "以前你是不是寄存了很多东西？",
                "如果你找我是为了取回你很久前寄存在这里的物品，",
                "那你还是回去吧，我可记不起来了。",
                "这也过去太长时间了...　",
                "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "~@getbackupgnow_bagfull",
                "你的包裹空间不足，整理一下再来吧。　",
                "<返 回/@Main>");
        }

        private static string GetWeaponName(TPlayObject player)
        {
            if (player?.m_UseItems == null || WeaponSlot < 0 || WeaponSlot >= player.m_UseItems.Length)
            {
                return "无";
            }

            var item = player.m_UseItems[WeaponSlot];
            if (item == null || item.wIndex <= 0)
            {
                return "无";
            }

            var name = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty;
            return string.IsNullOrWhiteSpace(name) ? "无" : name;
        }
    }
}
