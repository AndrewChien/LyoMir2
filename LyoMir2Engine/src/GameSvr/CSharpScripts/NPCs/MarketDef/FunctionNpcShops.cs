using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/function-npc-shops")]
    public sealed class FunctionNpcShops : IScriptModule
    {
        private const string LoveTargetVarKey = "FunctionNpc.Love.Target";
        private const string LoveSentCountVarKey = "FunctionNpc.Love.SentCount";
        private const string TaoyuanTargetVarKey = "FunctionNpc.Taoyuan.Target";

        private static readonly string[] TaoyuanSiegeMonsters =
        {
            "赤月恶魔",
            "双头金刚",
            "双头血魔",
            "牛魔王",
            "暗之牛魔王",
            "黄泉教主",
            "祖玛教主",
            "沃玛教主",
            "虹魔教主",
            "暗之触龙神",
            "触龙神",
            "重装使者",
            "地藏魔王",
            "暗之双头血魔",
            "暗之双头金刚",
            "暗之虹魔教主",
            "暗之骷髅精灵",
            "暗之沃玛教主",
            "暗之黄泉教主",
            "白野猪",
            "邪恶毒蛇",
            "尸王",
            "白野猪",
            "邪恶毒蛇",
            "尸王",
            "祖玛卫士",
            "祖玛卫士3",
            "祖玛雕像",
            "祖玛雕像3",
            "祖玛弓箭手",
            "祖玛弓箭手3",
            "祖玛卫士",
            "祖玛卫士3",
            "祖玛雕像",
            "祖玛雕像3",
            "祖玛弓箭手",
            "祖玛弓箭手3"
        };

        public void Register(ScriptRegistry registry)
        {
            RegisterBloodSwordCraft(registry);
            RegisterReclaim(registry.Npcs.For("Market_Def/功能NPC/回收-3"));
            RegisterLoveNpc(registry, "Market_Def/功能NPC/真爱-G002", 9);
            RegisterLoveNpc(registry, "Market_Def/功能NPC/真爱666-G002", 6);
            RegisterTaoyuanAdmin(registry.Npcs.For("Market_Def/功能NPC/桃源-N109"));
            RegisterWeaponForge(registry.Npcs.For("Market_Def/功能NPC/铸造-B351"));
            RegisterAttributeUpgrade(registry.Npcs.For("Market_Def/功能NPC/属性-H106"));
            RegisterHonorMedal(registry);
            RegisterGuarantee(registry.Npcs.For("Market_Def/功能NPC/担保-DB"));
            RegisterUnknownPalaceGuide(registry.Npcs.For("Market_Def/功能NPC/老人-E603"));
            RegisterBlank(registry.Npcs.For("Market_Def/功能NPC/空白-3"));
            RegisterPrison(registry.Npcs.For("Market_Def/功能NPC/监狱-0147"));
            RegisterCombatTestNpc(registry);
            RegisterGuildBattle(registry.Npcs.For("Market_Def/功能NPC/会战-3"));
            RegisterGuildDomination(registry.Npcs.For("Market_Def/功能NPC/争霸-ZM6"));
        }

        private static void RegisterBloodSwordCraft(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/功能NPC/赤血-R001";
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                craftRecipeOutputItemNames: new[] { "赤血魔剑" },
                services: NpcShopServices.Craft));

            MarketShopCommon.RegisterRawPage(registry.Npcs.For(npcFileName), "@main",
                "伴随着白日天门的开放，一种古老的兵器和六种神奇的药水",
                "重现玛法大陆，将六种神水注入兵器当中可以生成一把",
                "全新的兵器----<赤血魔剑>！",
                "佩带此剑的人都将受到诅咒，变成杀人狂魔！",
                "<打造[赤血魔剑]/@makedrug>",
                "<离开/@exit>");

            MarketShopCommon.RegisterRawPage(registry.Npcs.For(npcFileName), "@makedrug",
                "你已经收集完新武器和六重神水了吗？",
                "生成<赤血魔剑>还需要1000000金币哦",
                "<返回/@Main>");
        }

        private static void RegisterReclaim(NpcFileRegistry npc)
        {
            var creditItems = new[]
            {
                "炼狱", "银蛇", "魔杖", "幽灵项链", "生命项链", "天珠项链", "幽灵手套", "思贝儿手镯", "三眼手镯", "龙之戒指", "红宝石戒指", "铂金戒指", "命运之刃"
            };
            var girdItems = new[]
            {
                "圣战头盔", "圣战项链", "圣战手镯", "圣战戒指", "法神头盔", "法神项链", "法神手镯", "法神戒指", "天尊头盔", "天尊项链", "天尊手镯", "天尊戒指",
                "天魔神甲", "圣战宝甲", "法神披风", "霓裳羽衣", "天尊道袍", "天师长袍", "荣誉勋章41号", "荣誉勋章42号", "荣誉勋章43号", "荣誉勋章44号", "荣誉勋章45号"
            };
            var diamondItems = new[]
            {
                new ReclaimDefinition("井中月", 300),
                new ReclaimDefinition("嗜血", 300),
                new ReclaimDefinition("无极棍", 300),
                new ReclaimDefinition("黑铁头盔", 30),
                new ReclaimDefinition("绿色项链", 100),
                new ReclaimDefinition("恶魔铃铛", 100),
                new ReclaimDefinition("灵魂项链", 100),
                new ReclaimDefinition("心灵手镯", 30),
                new ReclaimDefinition("阎罗手套", 30),
                new ReclaimDefinition("骑士手镯", 30),
                new ReclaimDefinition("龙之手镯", 100),
                new ReclaimDefinition("力量戒指", 100),
                new ReclaimDefinition("紫碧螺", 100),
                new ReclaimDefinition("泰坦戒指", 100),
                new ReclaimDefinition("荣誉勋章31号", 100),
                new ReclaimDefinition("荣誉勋章32号", 100),
                new ReclaimDefinition("荣誉勋章33号", 100),
                new ReclaimDefinition("荣誉勋章34号", 100),
                new ReclaimDefinition("荣誉勋章35号", 100)
            };
            var creditReclaimItems = creditItems.Select(itemName => new ReclaimDefinition(itemName, 5)).ToArray();
            var girdReclaimItems = girdItems.Select(itemName => new ReclaimDefinition(itemName, 10)).ToArray();

            MarketShopCommon.RegisterRawPage(npc, "@main",
                "<COLOR=clLime 实现装备永久保值 避免未来装备泛滥> 高级装备可进行如下回收：",
                "※ <[声望]回收/@sw> ※ -- <仅用于勋章兑换 洗红名> --  <查看详细说明/@sm1>",
                "※ <[灵符]回收/@lf> ※ -- <仅用于装备属性升级> --     <查看详细说明/@sm2>",
                "※ <[金刚石]回收/@jgs> ※ -- <仅用于铸造高级武器> --   <查看详细说明/@sm3>",
                "<离 开/@exit>              <以上涉及所有功能完全免费，不收取任何费用>");

            npc.Page("@sm1", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "勋章兑换NPC：[荣誉勋章管理(土城仓库二楼)]\n[洗红名命令：@洗红名]");
                return true;
            });

            npc.Page("@sm2", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "属性升级NPC：[沙巴克铁匠(土城)]、[禁地守护人(王者禁地)]");
                return true;
            });

            npc.Page("@sm3", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "武器铸造NPC：[武器铸造师(苍月武器库)]");
                return true;
            });

            RegisterReclaimListPage(npc, "@sw",
                new[]
                {
                    "声望回收范围：",
                    "沃玛首饰、炼狱、魔杖、银蛇、命运之刃",
                    "当前回收价格：1件=声望×5"
                },
                creditReclaimItems,
                "@sw_reclaim()");
            RegisterReclaimAction(npc, "@sw_reclaim()", (context, player, itemName, amount) =>
            {
                if (context.Api.CheckCredit(player, ">", 250u))
                {
                    context.Api.MessageBox(player, "最多携带255点声望");
                    return false;
                }

                return true;
            }, (context, player, itemName, amount) =>
            {
                context.Api.GiveCredit(player, (uint)amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前声望：" + context.Api.GetCredit(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在声望回收范围之内");
            RegisterLegacyReclaimAction(npc, "@声望", creditReclaimItems, (context, player, itemName, amount) =>
            {
                if (context.Api.CheckCredit(player, ">", 250u))
                {
                    context.Api.MessageBox(player, "最多携带255点声望");
                    return false;
                }

                return true;
            }, (context, player, itemName, amount) =>
            {
                context.Api.GiveCredit(player, (uint)amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前声望：" + context.Api.GetCredit(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在声望回收范围之内", "@sw");

            RegisterReclaimListPage(npc, "@lf",
                new[]
                {
                    "灵符回收范围：",
                    "圣战套装、法神套装、天尊套装、六大重装、4级勋章",
                    "当前回收价格：1件=灵符×10"
                },
                girdReclaimItems,
                "@lf_reclaim()");
            RegisterReclaimAction(npc, "@lf_reclaim()", null, (context, player, itemName, amount) =>
            {
                context.Api.GiveGameGird(player, amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前灵符：" + context.Api.GetGameGird(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在灵符回收范围之内");
            RegisterLegacyReclaimAction(npc, "@灵符", girdReclaimItems, null, (context, player, itemName, amount) =>
            {
                context.Api.GiveGameGird(player, amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前灵符：" + context.Api.GetGameGird(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在灵符回收范围之内", "@lf");

            RegisterReclaimListPage(npc, "@jgs",
                new[]
                {
                    "金刚石回收范围：",
                    "祖玛首饰、井中月、嗜血、无极棍、3级勋章",
                    "当前回收价格：武器×300  黑头-阎罗-心灵-骑士×30  其他×100"
                },
                diamondItems,
                "@jgs_reclaim()");
            RegisterReclaimAction(npc, "@jgs_reclaim()", null, (context, player, itemName, amount) =>
            {
                context.Api.GiveGameDiamond(player, amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前金刚石：" + context.Api.GetGameDiamond(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在金刚石回收范围之内");
            RegisterLegacyReclaimAction(npc, "@金刚石", diamondItems, null, (context, player, itemName, amount) =>
            {
                context.Api.GiveGameDiamond(player, amount);
                context.Api.LocalMessage(player, "提示：[" + itemName + "]回收成功　当前金刚石：" + context.Api.GetGameDiamond(player), MsgColor.Green, MsgType.Say);
            }, "当前物品不在金刚石回收范围之内", "@jgs");

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterReclaimListPage(NpcFileRegistry npc, string pageKey, string[] headerLines, ReclaimDefinition[] items, string actionPageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                foreach (var line in headerLines)
                {
                    dialog.Say(line);
                }

                for (var i = 0; i < items.Length; i += 2)
                {
                    var first = "<" + items[i].ItemName + "/" + actionPageKey.Replace("()", "(" + items[i].ItemName + "," + items[i].Amount + ")") + ">";
                    if (i + 1 >= items.Length)
                    {
                        dialog.Say(first);
                        continue;
                    }

                    var second = "<" + items[i + 1].ItemName + "/" + actionPageKey.Replace("()", "(" + items[i + 1].ItemName + "," + items[i + 1].Amount + ")") + ">";
                    dialog.Say(first + "    " + second);
                }

                dialog.Say("<返回/@main>");
                return true;
            });
        }

        private static void RegisterReclaimAction(
            NpcFileRegistry npc,
            string pageKey,
            Func<ScriptContext, TPlayObject, string, int, bool> canReclaim,
            Action<ScriptContext, TPlayObject, string, int> reward,
            string unsupportedMessage)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                var itemName = call.Args.Count > 0 ? call.Args[0] : string.Empty;
                var amount = call.Args.Count > 1 && int.TryParse(call.Args[1], out var parsedAmount) ? parsedAmount : 0;
                if (string.IsNullOrWhiteSpace(itemName) || amount <= 0)
                {
                    context.Api.LocalMessage(player, "提示：" + unsupportedMessage, MsgColor.Green, MsgType.Say);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                if (TryRejectUnableToDisassemble(context, player, call, itemName))
                {
                    return true;
                }

                if (canReclaim != null && !canReclaim(context, player, itemName, amount))
                {
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                if (!context.Api.HasItem(player, itemName, 1) || !context.Api.TakeItem(player, itemName, 1))
                {
                    context.Api.LocalMessage(player, "提示：当前物品不在回收范围之内，或背包中没有该物品", MsgColor.Green, MsgType.Say);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                reward(context, player, itemName, amount);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void RegisterLegacyReclaimAction(
            NpcFileRegistry npc,
            string pageKey,
            ReclaimDefinition[] items,
            Func<ScriptContext, TPlayObject, string, int, bool> canReclaim,
            Action<ScriptContext, TPlayObject, string, int> reward,
            string unsupportedMessage,
            string listPageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                var itemName = ResolveLegacyReclaimItemName(call);
                var definition = items.FirstOrDefault(item => string.Equals(item.ItemName, itemName, StringComparison.OrdinalIgnoreCase));
                if (definition == null)
                {
                    dialog.Say("请从回收列表中选择需要回收的物品。");
                    dialog.Say("<返回/" + listPageKey + ">");
                    return true;
                }

                if (TryRejectUnableToDisassemble(context, player, call, definition.ItemName))
                {
                    return true;
                }

                if (canReclaim != null && !canReclaim(context, player, definition.ItemName, definition.Amount))
                {
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                if (!context.Api.HasItem(player, definition.ItemName, 1) || !context.Api.TakeItem(player, definition.ItemName, 1))
                {
                    context.Api.LocalMessage(player, "提示：" + unsupportedMessage + "，或背包中没有该物品", MsgColor.Green, MsgType.Say);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                reward(context, player, definition.ItemName, definition.Amount);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static bool TryRejectUnableToDisassemble(ScriptContext context, TPlayObject player, NpcPageCall call, string itemName)
        {
            if (!context.Api.HasBagItemStandardBindFlag(player, itemName, GoodItem.BindUnableToDisassemble))
            {
                return false;
            }

            context.Api.LocalMessage(player, "提示：[" + itemName + "]禁止分解或回收", MsgColor.Green, MsgType.Say);
            context.Api.CloseNpcDialog(player, call);
            return true;
        }

        private static string ResolveLegacyReclaimItemName(NpcPageCall call)
        {
            var itemName = call?.Args.Count > 0 ? call.Args[0] : call?.Input;
            itemName = (itemName ?? string.Empty).Trim();
            if (itemName.Length == 0)
            {
                return string.Empty;
            }

            var firstSpace = itemName.IndexOf(' ');
            return firstSpace > 0 ? itemName.Substring(0, firstSpace) : itemName;
        }

        private sealed class ReclaimDefinition
        {
            public ReclaimDefinition(string itemName, int amount)
            {
                ItemName = itemName;
                Amount = amount;
            }

            public string ItemName { get; }
            public int Amount { get; }
        }

        private static void RegisterLoveNpc(ScriptRegistry registry, string npcFileName, int roseGameGoldPrice)
        {
            registry.RegisterNpcShop(new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.UseItemName));

            var npc = registry.Npcs.For(npcFileName);
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "千里姻缘一线牵，万年修得共枕眠。",
                "还有什么能比<COLOR=clRed 玫瑰花>更能表达你的爱意、证明你的真心呢？！",
                "赶紧行动吧，赠送<COLOR=clRed 玫瑰花>全区逐条显示哦！",
                "<赠送[玫瑰花]/@shua>          <使用[玫瑰花]/@yhua>",
                "<进入[爱的小屋]/@jwu>        <[爱的印记]/@ke>        <[女性玩家认证]/@MM>",
                "<回城/@back2>");

            npc.Page("@back2", (context, player, call, dialog) =>
            {
                if (context.Api.GetFlag(player, 168))
                {
                    context.Api.Teleport(player, "0", 333, 268);
                    return true;
                }

                context.Api.Teleport(player, "3", 330, 330);
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@jwu",
                "　",
                "通过<视频认证>的真正女性玩家可以直接传送到<爱的小屋>",
                "男性玩家和人妖则需要通过<爱情长廊>才能到达",
                "爱的小屋每三小时刷新一个<虹魔教主>，杀死虹魔教主就有可能获得",
                "传说中的<爱情戒>：<COLOR=clFuchsia 攻击0-9 魔法0-9 道术0-9，超负载特性>",
                "<直传[爱的小屋]/@jinwu>     <进入[爱情长廊]/@jinwu2>",
                "<返回/@main>");

            npc.Page("@jinwu", (context, player, call, dialog) =>
            {
                if (context.Api.CheckRenewLevel(player, "=", 1))
                {
                    context.Api.Teleport(player, "F002", 50, 50);
                    return true;
                }

                context.Api.Teleport(player, "M100A", 286, 281);
                return true;
            });

            npc.Page("@jinwu2", (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, "M100A", 286, 281);
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@ke",
                "　",
                "使用9朵<COLOR=clRed 玫瑰花>可以为爱情戒或玫瑰勋章重新命名。",
                "请先将需要命名的物品佩戴到指定位置，再输入新名字。",
                "<重新命名[爱情戒]/@@useitemname8>",
                "<重新命名[壹万朵玫瑰]/@@useitemname2>",
                "<返回/@main>");

            RegisterLoveRenamePage(npc, "@@useitemname2", Grobal2.U_RIGHTHAND, new[] { "壹萬朵玫瑰", "10000朵玫瑰", "一万朵玫瑰" }, "请先佩带壹万朵玫瑰", requireLeftRingEmpty: false);
            RegisterLoveRenamePage(npc, "@@useitemname8", Grobal2.U_RINGR, new[] { "爱情戒" }, "请先将爱情戒佩带于拿刀一侧的戒指位置上", requireLeftRingEmpty: true);
            npc.Page("@ChangeName", CompleteLoveRename);

            npc.Page("@MM", (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, "真正的女性玩家可联系客服进行视频认证\n　\n经过认证的女性玩家可以获得直达[爱的小屋]的权利\n　\n并且人物名字七彩变色");
                return true;
            });

            npc.Page("@yhua", (context, player, call, dialog) =>
            {
                dialog.Say("<COLOR=clRed 玫瑰花>不仅仅是爱的传达，还可以在我这里兑换各种个性服务哦！");
                dialog.Say("<9朵兑换[一心一意]烟花/@9hua>      <9朵兑换[心心相印]烟花/@9xin>");
                dialog.Say("<99朵兑换[求婚戒指]/@99jie>      <99朵更换[个性发型]/@99fa>");
                dialog.Say("<999朵与勋章融合/@qu999>      <10000朵与勋章融合/@qu10000>     <1朵特修全身装备/@texiu>");
                dialog.Say("您当前拥有<COLOR=clRed 玫瑰花>：" + context.Api.GetGamePoint(player) + "朵                              <返回/@main>");
                return true;
            });

            npc.Page("@texiu", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGamePoint(player, ">=", 1) || context.Api.TakeGamePoint(player, 1) != 1)
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                context.Api.RepairAllItems(player);
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@qu10000",
                "10000朵玫瑰可以与43、44、45号荣誉勋章进行100%镶嵌融合",
                "镶嵌融合后，绑定人物，不可交易，永不爆出，可自主命名",
                "属性(包括升级后属性)额外增加：攻击3-6 魔法3-6 道术3-6",
                "<与43号勋章融合/@R43>    <与44号勋章融合/@R44>    <与45号勋章融合/@R45>",
                "<返回/@yhua>                                   <融合时请注意包裹留空>");

            MarketShopCommon.RegisterRawPage(npc, "@qu999",
                "999朵玫瑰可以与43、44、45号荣誉勋章进行100%镶嵌融合",
                "镶嵌融合后，不绑定人物，可以交易",
                "除勋章原有属性(包括升级后属性)，额外增加：攻击1-3 魔法1-3 道术1-3",
                "<与43号勋章融合/@Y43>    <与44号勋章融合/@Y44>    <与45号勋章融合/@Y45>",
                "<返回/@yhua>                                   <融合时请注意包裹留空>");

            RegisterLoveMedalFusionPage(npc, "@R43", 10000, "荣誉勋章43号", "壹萬朵玫瑰", 2);
            RegisterLoveMedalFusionPage(npc, "@R44", 10000, "荣誉勋章44号", "10000朵玫瑰", 3);
            RegisterLoveMedalFusionPage(npc, "@R45", 10000, "荣誉勋章45号", "一万朵玫瑰", 4);
            RegisterLoveMedalFusionPage(npc, "@Y43", 999, "荣誉勋章43号", "玖玖玖朵玫瑰", 2);
            RegisterLoveMedalFusionPage(npc, "@Y44", 999, "荣誉勋章44号", "999朵玫瑰", 3);
            RegisterLoveMedalFusionPage(npc, "@Y45", 999, "荣誉勋章45号", "九九九朵玫瑰", 4);

            RegisterLoveItemExchangePage(npc, "@9hua", 9, "一心一意包");
            RegisterLoveItemExchangePage(npc, "@9xin", 9, "心心相印包");
            RegisterLoveItemExchangePage(npc, "@99jie", 99, "求婚戒指");
            npc.Page("@99fa", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGamePoint(player, ">=", 99) || context.Api.TakeGamePoint(player, 99) != 99)
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                context.Api.SetHair(player, 0);
                context.Api.LocalMessage(player, "提示：您的发型已经改变！", MsgColor.Green, MsgType.Hint);
                context.Api.Goto(dialog, "@yhua");
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@shua",
                "　",
                "使用说明：先在输入框内输入<赠送对象名字>",
                "<输入赠送对象名字/@@InPutString9>",
                "<返回/@main>");

            npc.RequestInput("@@InPutString9", (context, player, call, input, dialog) =>
            {
                var targetName = (input ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(targetName))
                {
                    context.Api.MessageBox(player, "请输入赠送对象名字");
                    return true;
                }

                if (player != null && string.Equals(targetName, player.m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    context.Api.MessageBox(player, "禁止自己送给自己");
                    return true;
                }

                var target = context.Api.FindOnlinePlayer(targetName);
                if (target == null)
                {
                    dialog.Say("　");
                    dialog.Say("很遗憾，" + targetName + " 不在线，赶紧联系一下TA吧！");
                    dialog.Say("<返回/@main>");
                    return true;
                }

                context.Api.SetVar(player, LoveTargetVarKey, target.m_sCharName);
                context.Api.SetVar(player, LoveSentCountVarKey, "0");
                ShowLoveGiftOptions(context, player, dialog, roseGameGoldPrice, target.m_sCharName);
                return true;
            });

            RegisterLoveGiftPage(npc, "@1d", 1, roseGameGoldPrice);
            RegisterLoveGiftPage(npc, "@10d", 10, roseGameGoldPrice);
            RegisterLoveGiftPage(npc, "@100d", 100, roseGameGoldPrice);
            RegisterLoveGiftPage(npc, "@1000d", 1000, roseGameGoldPrice);
            RegisterLoveGiftPage(npc, "@10000d", 10000, roseGameGoldPrice);

            npc.Page("@exit", (context, player, call, dialog) =>
            {
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void RegisterLoveRenamePage(NpcFileRegistry npc, string pageKey, int slot, string[] allowedItemNames, string missingMessage, bool requireLeftRingEmpty)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (requireLeftRingEmpty && context.Api.HasEquippedItem(player, Grobal2.U_RINGL))
                {
                    context.Api.MessageBox(player, "为防止重新命名出错请先将其他戒指摘掉\n　\n并将爱情戒佩带于拿刀一侧的戒指位置上");
                    return true;
                }

                var matched = false;
                for (var i = 0; i < allowedItemNames.Length; i++)
                {
                    if (context.Api.HasEquippedItem(player, slot, allowedItemNames[i]))
                    {
                        matched = true;
                        break;
                    }
                }

                if (!matched)
                {
                    context.Api.MessageBox(player, missingMessage);
                    return true;
                }

                return CompleteLoveRename(context, player, call, dialog);
            });
        }

        private static bool CompleteLoveRename(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!CanRenameLoveItem(context, player))
            {
                context.Api.MessageBox(player, "请先佩带可重新命名的爱情戒或玫瑰勋章");
                return true;
            }

            if (!context.Api.CheckGamePoint(player, ">=", 9) || context.Api.TakeGamePoint(player, 9) != 9)
            {
                context.Api.MessageBox(player, "重新命名需要消耗9朵玫瑰");
                return true;
            }

            context.Api.SetChangeItemNameFlag(player, true);
            context.Api.LocalMessage(player, "提示：重新命名成功！！！", MsgColor.Green, MsgType.Hint);
            context.Api.CloseNpcDialog(player, call);
            return true;
        }

        private static bool CanRenameLoveItem(ScriptContext context, TPlayObject player)
        {
            return context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND, "壹萬朵玫瑰")
                || context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND, "10000朵玫瑰")
                || context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND, "一万朵玫瑰")
                || (!context.Api.HasEquippedItem(player, Grobal2.U_RINGL)
                    && context.Api.HasEquippedItem(player, Grobal2.U_RINGR, "爱情戒"));
        }

        private static void RegisterLoveMedalFusionPage(NpcFileRegistry npc, string pageKey, int roseCost, string medalName, string outputItemName, int valueIndex)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGamePoint(player, ">=", roseCost))
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                if (!context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND, medalName))
                {
                    context.Api.MessageBox(player, "请先将" + medalName.Substring("荣誉勋章".Length) + "勋章佩戴好！");
                    return true;
                }

                var currentValue = context.Api.GetEquippedItemValue(player, Grobal2.U_RIGHTHAND, valueIndex);
                if (currentValue < 0 || currentValue > 4)
                {
                    context.Api.MessageBox(player, "当前勋章属性已经不支持玫瑰融合");
                    return true;
                }

                if (!context.Api.CheckBagSpace(player, outputItemName, 1))
                {
                    context.Api.MessageBox(player, "包裹空间不足，或融合后的物品不存在");
                    return true;
                }

                if (context.Api.TakeGamePoint(player, roseCost) != roseCost)
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                if (!context.Api.TakeEquippedItem(player, Grobal2.U_RIGHTHAND, medalName))
                {
                    context.Api.GiveGamePoint(player, roseCost);
                    context.Api.MessageBox(player, "勋章扣除失败，请稍后再试");
                    return true;
                }

                if (!context.Api.GiveItemWithValue(player, outputItemName, 1, valueIndex, currentValue + 3))
                {
                    context.Api.GiveGamePoint(player, roseCost);
                    context.Api.MessageBox(player, "融合物品发放失败，请联系管理员处理");
                    return true;
                }

                context.Api.LocalMessage(player, "[提示]：融合完成!!!", MsgColor.Green, MsgType.Hint);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void RegisterLoveItemExchangePage(NpcFileRegistry npc, string pageKey, int roseCost, string itemName)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!context.Api.CheckGamePoint(player, ">=", roseCost))
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                if (!context.Api.CheckBagSpace(player, itemName, 1))
                {
                    context.Api.MessageBox(player, "包裹空间不足，或兑换物品不存在");
                    return true;
                }

                if (context.Api.TakeGamePoint(player, roseCost) != roseCost)
                {
                    context.Api.MessageBox(player, "玫瑰花数量不足！");
                    return true;
                }

                if (!context.Api.GiveItem(player, itemName, 1))
                {
                    context.Api.GiveGamePoint(player, roseCost);
                    context.Api.MessageBox(player, "兑换失败，请稍后再试");
                    return true;
                }

                context.Api.LocalMessage(player, "提示：兑换成功！", MsgColor.Green, MsgType.Hint);
                context.Api.Goto(dialog, "@yhua");
                return true;
            });
        }

        private static void RegisterLoveGiftPage(NpcFileRegistry npc, string pageKey, int roseCount, int roseGameGoldPrice)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                var targetName = context.Api.GetVar(player, LoveTargetVarKey, string.Empty);
                var target = context.Api.FindOnlinePlayer(targetName);
                if (target == null)
                {
                    context.Api.LocalMessage(player, targetName + "已经下线，无法赠送！", MsgColor.Red, MsgType.Hint);
                    context.Api.CloseNpcDialog(player, call);
                    return true;
                }

                var cost = roseCount * roseGameGoldPrice;
                if (!context.Api.CheckGameGold(player, ">=", cost) || context.Api.TakeGameGold(player, cost) != cost)
                {
                    context.Api.MessageBox(player, "元宝不足，无法赠送");
                    return true;
                }

                context.Api.GiveGamePoint(target, roseCount);
                var sentCount = GetLoveSentCount(context, player) + roseCount;
                context.Api.SetVar(player, LoveSentCountVarKey, sentCount.ToString());
                context.Api.GlobalMessage("玩家[" + player.m_sCharName + "]为[" + target.m_sCharName + "]送上玫瑰花★" + sentCount + "朵★", MsgColor.Red, MsgType.System);
                context.Api.LocalMessage(target, "玫瑰花增加：" + roseCount + "朵", MsgColor.Green, MsgType.Hint);
                ShowLoveGiftOptions(context, player, dialog, roseGameGoldPrice, target.m_sCharName);
                return true;
            });
        }

        private static void ShowLoveGiftOptions(ScriptContext context, TPlayObject player, NpcDialog dialog, int roseGameGoldPrice, string targetName)
        {
            dialog.Say("你想赠送给◆" + targetName + "◆多少朵<COLOR=clRed 玫瑰花>呢？999朵？一万朵？");
            dialog.Say("<赠送1朵给/@1d>      " + targetName);
            dialog.Say("<赠送10朵给/@10d>     " + targetName);
            dialog.Say("<赠送100朵给/@100d>    " + targetName);
            dialog.Say("<赠送1000朵给/@1000d>   " + targetName);
            dialog.Say("<赠送10000朵给/@10000d>  " + targetName);
            var activityText = roseGameGoldPrice == 6 ? "每朵花6元宝(活动)" : "每朵花9元宝";
            dialog.Say("注：<赠送玫瑰花数量会在全区逐条累计显示 " + activityText + ">");
            dialog.Say("当前累计赠送：" + GetLoveSentCount(context, player) + "朵        <返回/@main>");
        }

        private static int GetLoveSentCount(ScriptContext context, TPlayObject player)
        {
            var raw = context.Api.GetVar(player, LoveSentCountVarKey, "0");
            return int.TryParse(raw, out var value) && value > 0 ? value : 0;
        }

        private static void RegisterTaoyuanAdmin(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var targetName = GetTaoyuanTargetName(context, player);
                dialog.Say("　");
                dialog.Say("<元宝充值/@@InPutInteger6>   <封停人物/@01>   <解封人物/@02>   <视频认证/@03>   <删除认证/@03A>");
                dialog.Say("<监狱惩罚/@04>   <永久收监/@05>   <清空包裹/@06>   <怪物攻城/@07>");
                dialog.Say("<赢送清零/@08>   <制造物品/@09>");
                dialog.Say("<输入玩家名字/@@InPutString6>     当前玩家：" + targetName + "      <名字清空/@del>     <土城/@tu>  <比奇/@bi>");
                dialog.Say("赌场赢 " + context.Api.GetGlobalInt("G12") + "     赌场送 " + context.Api.GetGlobalInt("G11") + "     祝福油类 " + context.Api.GetGlobalInt("G5") + "     注册人物 " + context.Api.GetGlobalInt("G1"));
                return true;
            });

            npc.RequestInput("@@InPutString6", (context, player, call, input, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var targetName = (input ?? string.Empty).Trim();
                context.Api.SetVar(player, TaoyuanTargetVarKey, string.IsNullOrWhiteSpace(targetName) ? "◆" : targetName);
                if (context.Api.IsOnlinePlayer(targetName))
                {
                    context.Api.LocalMessage(player, "提示：[" + targetName + "]在线", MsgColor.Red, MsgType.Hint);
                    context.Api.Goto(dialog, "@main");
                    return true;
                }

                context.Api.MessageBox(player, "此人不在线");
                context.Api.Goto(dialog, "@main");
                return true;
            });

            npc.RequestInput("@@InPutInteger6", (context, player, call, input, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var target = GetTaoyuanTarget(context, player);
                if (target == null)
                {
                    context.Api.MessageBox(player, "此人不在线");
                    return true;
                }

                if (!int.TryParse((input ?? string.Empty).Trim(), out var amount) || amount <= 0)
                {
                    context.Api.MessageBox(player, "请输入有效的元宝数量");
                    return true;
                }

                var targetName = target.m_sCharName;
                var given = context.Api.GiveGameGold(target, amount);
                context.Api.LocalMessage(player, "充值提示：已经向[" + targetName + "]充值元宝[" + given + "]", MsgColor.Red, MsgType.Hint);
                context.Api.GlobalMessage("★玩家[" + targetName + "]元宝充值成功，获得" + given + "元宝.本游戏元宝仅限购买辅助物品(如：喇叭、烟花)及玩家之间交易！", MsgColor.Green, MsgType.System);
                context.Api.LocalMessage(target, "充值提示：元宝成功到帐" + given + "个", MsgColor.Red, MsgType.Hint);
                context.Api.LocalMessage(target, "感谢您对本游戏的鼎力支持！", MsgColor.Green, MsgType.Hint);
                context.Api.MessageBox(target, "元宝充值成功\n　\n元宝到帐：" + given + "个\n　\n查询命令：@元宝");
                return true;
            });

            npc.Page("@tu", (context, player, call, dialog) =>
            {
                if (EnsureTaoyuanAdmin(context, player, dialog))
                {
                    context.Api.Teleport(player, "3", 330, 330);
                }

                return true;
            });

            npc.Page("@bi", (context, player, call, dialog) =>
            {
                if (EnsureTaoyuanAdmin(context, player, dialog))
                {
                    context.Api.Teleport(player, "0", 333, 266);
                }

                return true;
            });

            npc.Page("@del", (context, player, call, dialog) =>
            {
                if (EnsureTaoyuanAdmin(context, player, dialog))
                {
                    context.Api.SetVar(player, TaoyuanTargetVarKey, "◆");
                    context.Api.Goto(dialog, "@main");
                }

                return true;
            });

            npc.Page("@01", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var targetName = GetTaoyuanTargetName(context, player);
                if (string.IsNullOrWhiteSpace(targetName) || targetName == "◆")
                {
                    context.Api.MessageBox(player, "请先输入玩家名字");
                    return true;
                }

                context.Api.AddDenyCharName(targetName, true);
                var target = context.Api.FindOnlinePlayer(targetName);
                if (target != null)
                {
                    context.Api.Kick(target);
                }

                context.Api.LocalMessage(player, "提示：[" + targetName + "]已禁封", MsgColor.Green, MsgType.Hint);
                return true;
            });

            npc.Page("@02", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var targetName = GetTaoyuanTargetName(context, player);
                if (string.IsNullOrWhiteSpace(targetName) || targetName == "◆")
                {
                    context.Api.MessageBox(player, "请先输入玩家名字");
                    return true;
                }

                context.Api.RemoveDenyCharName(targetName);
                context.Api.LocalMessage(player, "提示：[" + targetName + "]解封成功", MsgColor.Green, MsgType.Hint);
                return true;
            });

            npc.Page("@03", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var target = GetTaoyuanTarget(context, player);
                if (target == null)
                {
                    context.Api.MessageBox(player, "此人不在线");
                    return true;
                }

                context.Api.RenewLevel(target, 1, 0, 0);
                for (var i = 0; i < 3; i++)
                {
                    context.Api.GlobalMessage("恭喜女性玩家【" + target.m_sCharName + "】通过视频认证!!!", MsgColor.Red, MsgType.System);
                }

                context.Api.GlobalMessage("视频认证的女性玩家享受七彩名字+直传[爱的小屋]特权", MsgColor.Red, MsgType.System);
                context.Api.MessageBox(target, "恭喜通过视频认证\n　\n您可享受七彩名字+直传[爱的小屋]特权");
                return true;
            });

            npc.Page("@03A", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var target = GetTaoyuanTarget(context, player);
                if (target == null)
                {
                    context.Api.MessageBox(player, "此人不在线");
                    return true;
                }

                context.Api.ResetRenewLevel(target);
                return true;
            });

            npc.Page("@04", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var target = GetTaoyuanTarget(context, player);
                if (target == null)
                {
                    context.Api.MessageBox(player, "此人不在线");
                    return true;
                }

                context.Api.Teleport(target, "0147", 5, 10);
                return true;
            });

            npc.Page("@05", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var target = GetTaoyuanTarget(context, player);
                if (target == null)
                {
                    context.Api.MessageBox(player, "此人不在线");
                    return true;
                }

                context.Api.Teleport(target, "T2361", 0, 0);
                return true;
            });

            npc.Page("@06", (context, player, call, dialog) =>
            {
                if (EnsureTaoyuanAdmin(context, player, dialog))
                {
                    context.Api.ClearBagItems(player);
                }

                return true;
            });

            npc.Page("@07", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                dialog.Say("　");
                dialog.Say("<比奇皇宫/@10bi>    <苍月岛/@10cang>    <封魔谷/@10gu>");
                dialog.Say("<返回/@main>");
                return true;
            });

            RegisterTaoyuanSiege(npc, "@10bi", "0", 344, 192, 338, 198, 5, 20, "怪物攻城：大量BOSS攻入了比奇皇宫！！！");
            RegisterTaoyuanSiege(npc, "@10cang", "5", 177, 365, 177, 365, 5, 30, "怪物攻城：大量BOSS攻入了苍月岛！！！");
            RegisterTaoyuanSiege(npc, "@10gu", "4", 268, 256, 268, 256, 5, 30, "怪物攻城：大量BOSS攻入了封魔谷！！！");

            npc.Page("@08", (context, player, call, dialog) =>
            {
                if (EnsureTaoyuanAdmin(context, player, dialog))
                {
                    context.Api.SetGlobalInt("G11", 0);
                    context.Api.SetGlobalInt("G12", 0);
                }

                return true;
            });

            npc.Page("@09", (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                var itemName = GetTaoyuanTargetName(context, player);
                if (string.IsNullOrWhiteSpace(itemName) || itemName == "◆")
                {
                    context.Api.MessageBox(player, "请先输入要制造的物品名");
                    return true;
                }

                if (context.Api.GiveItem(player, itemName, 1))
                {
                    context.Api.LocalMessage(player, "提示：[" + itemName + "]制作成功", MsgColor.Green, MsgType.Hint);
                    return true;
                }

                context.Api.MessageBox(player, "物品名称不存在或发放失败");
                return true;
            });
        }

        private static bool EnsureTaoyuanAdmin(ScriptContext context, TPlayObject player, NpcDialog dialog)
        {
            if (context.Api.IsAdmin(player))
            {
                return true;
            }

            dialog?.Say("权限不足。");
            return false;
        }

        private static string GetTaoyuanTargetName(ScriptContext context, TPlayObject player)
        {
            var targetName = context.Api.GetVar(player, TaoyuanTargetVarKey, "◆");
            return string.IsNullOrWhiteSpace(targetName) ? "◆" : targetName.Trim();
        }

        private static TPlayObject GetTaoyuanTarget(ScriptContext context, TPlayObject player)
        {
            var targetName = GetTaoyuanTargetName(context, player);
            return targetName == "◆" ? null : context.Api.FindOnlinePlayer(targetName);
        }

        private static void RegisterTaoyuanSiege(NpcFileRegistry npc, string pageKey, string mapName, int missionX, int missionY, int spawnX, int spawnY, int count, int range, string message)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!EnsureTaoyuanAdmin(context, player, dialog))
                {
                    return true;
                }

                foreach (var monsterName in TaoyuanSiegeMonsters)
                {
                    context.Api.MonGenMission(mapName, missionX, missionY, spawnX, spawnY, monsterName, range, count);
                }

                for (var i = 0; i < 9; i++)
                {
                    context.Api.GlobalMessage(message, MsgColor.Red, MsgType.System);
                }

                return true;
            });
        }

        private static void RegisterAttributeUpgrade(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "真没有想到,除我之外居然还有人发现这里",
                "我一生都在追寻如何提高装备的属性，并最终获得了成功",
                "但却被魔王关进了这个封闭的禁地里！",
                "※<去幻境七层/@h007>※",
                "※<提高装备属性/@tigao>※ [<免费提升，无须元宝>]",
                "　                                             <留在此地/@exit>");

            npc.Page("@h007", (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, "H007", 162, 172);
                return true;
            });

            MarketShopCommon.RegisterRawPage(npc, "@tigao",
                "每次提升装备的属性需要消耗一张<灵符> 成功率1%",
                "每种属性最多提升<２点>，提升失败装备不会破碎",
                "<升级-衣服/@ti1>  <升级-头盔/@tou1>  <升级-项链/@lian1>  <升级-手镯/@zhuo1>  <升级-戒指/@jie1>",
                "<离开/@exit>");

            MarketShopCommon.RegisterRawPage(npc, "@ti1",
                "衣服属性提升",
                "※<加-攻击/@ti11>※   ※<加-魔法/@ti12>※   ※<加-道术/@ti13>※",
                "　                                              <返回/@tigao>");
            RegisterAttributeUpgradePage(npc, "@ti11", Grobal2.U_DRESS, 2, "@ti1");
            RegisterAttributeUpgradePage(npc, "@ti12", Grobal2.U_DRESS, 3, "@ti1");
            RegisterAttributeUpgradePage(npc, "@ti13", Grobal2.U_DRESS, 4, "@ti1");

            MarketShopCommon.RegisterRawPage(npc, "@tou1",
                "头盔属性提升",
                "※<加-攻击/@tou11>※   ※<加-魔法/@tou12>※   ※<加-道术/@tou13>※",
                "　                                              <返回/@tigao>");
            RegisterAttributeUpgradePage(npc, "@tou11", Grobal2.U_HELMET, 2, "@tou1");
            RegisterAttributeUpgradePage(npc, "@tou12", Grobal2.U_HELMET, 3, "@tou1");
            RegisterAttributeUpgradePage(npc, "@tou13", Grobal2.U_HELMET, 4, "@tou1");

            MarketShopCommon.RegisterRawPage(npc, "@lian1",
                "项链属性提升",
                "※<加-攻击/@lian11>※   ※<加-魔法/@lian12>※   ※<加-道术/@lian13>※",
                "　                                              <返回/@tigao>");
            RegisterAttributeUpgradePage(npc, "@lian11", Grobal2.U_NECKLACE, 2, "@lian1");
            RegisterAttributeUpgradePage(npc, "@lian12", Grobal2.U_NECKLACE, 3, "@lian1");
            RegisterAttributeUpgradePage(npc, "@lian13", Grobal2.U_NECKLACE, 4, "@lian1");

            MarketShopCommon.RegisterRawPage(npc, "@zhuo1",
                "手镯属性提升",
                "※<加-攻击/@zhuo11>※   ※<加-魔法/@zhuo12>※   ※<加-道术/@zhuo13>※",
                "注：请将需要升级的手镯佩带在拿刀的一侧",
                "　                                              <返回/@tigao>");
            RegisterAttributeUpgradePage(npc, "@zhuo11", Grobal2.U_ARMRINGR, 2, "@zhuo1");
            RegisterAttributeUpgradePage(npc, "@zhuo12", Grobal2.U_ARMRINGR, 3, "@zhuo1");
            RegisterAttributeUpgradePage(npc, "@zhuo13", Grobal2.U_ARMRINGR, 4, "@zhuo1");

            MarketShopCommon.RegisterRawPage(npc, "@jie1",
                "戒指属性提升",
                "※<加-攻击/@jie11>※   ※<加-魔法/@jie12>※   ※<加-道术/@jie13>※",
                "注：请将需要升级的戒指佩带在拿刀的一侧",
                "　                                              <返回/@tigao>");
            RegisterAttributeUpgradePage(npc, "@jie11", Grobal2.U_RINGR, 2, "@jie1");
            RegisterAttributeUpgradePage(npc, "@jie12", Grobal2.U_RINGR, 3, "@jie1");
            RegisterAttributeUpgradePage(npc, "@jie13", Grobal2.U_RINGR, 4, "@jie1");

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterAttributeUpgradePage(NpcFileRegistry npc, string pageKey, int slot, int valueIndex, string returnPageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (player == null
                    || !context.Api.HasEquippedItem(player, slot)
                    || context.Api.GetEquippedItemValue(player, slot, valueIndex) >= 2
                    || !context.Api.CheckGameGird(player, ">", 0))
                {
                    context.Api.MessageBox(player, "每种属性最多提升２点，每次需要消耗一张灵符");
                    return true;
                }

                if (context.Api.TakeGameGird(player, 1) != 1)
                {
                    context.Api.MessageBox(player, "每种属性最多提升２点，每次需要消耗一张灵符");
                    return true;
                }

                if (context.Api.RollChance(11, 1200))
                {
                    context.Api.IncrementEquippedItemValue(player, slot, valueIndex, 1, 2);
                    context.Api.LocalMessage(player, "装备升级成功", MsgColor.Green, MsgType.Hint);
                }
                else
                {
                    context.Api.LocalMessage(player, "装备升级未成功!!!", MsgColor.Red, MsgType.Hint);
                }

                dialog.Goto(returnPageKey);
                return true;
            });
        }

        private static void RegisterWeaponForge(NpcFileRegistry npc)
        {
            var recipes = new[]
            {
                new WeaponForgeRecipe("怒斩", "@duan01", "@duan1", "@duanA1", "@duanA1A", "@duan11", "@duan111", 5, 5000, 10000),
                new WeaponForgeRecipe("龙牙", "@duan02", "@duan2", "@duanA2", "@duanA2A", "@duan21", "@duan211", 5, 5000, 10000),
                new WeaponForgeRecipe("无极棍", "@duan03", "@duan3", "@duanA3", "@duanA3A", "@duan31", "@duan311", 5, 5000, 10000),
                new WeaponForgeRecipe("屠龙", "@duan04", "@duan4", "@duanA4", "@duanA4A", "@duan41", "@duan411", 10, 15000, 30000),
                new WeaponForgeRecipe("嗜魂法杖", "@duan05", "@duan5", "@duanA5", "@duanA5A", "@duan51", "@duan511", 10, 15000, 30000),
                new WeaponForgeRecipe("逍遥扇", "@duan06", "@duan6", "@duanA6", "@duanA6A", "@duan61", "@duan611", 10, 15000, 30000),
                new WeaponForgeRecipe("裁决之杖", "@duan07", "@duan7", "@duanA7", "@duanA7A", "@duan77", "@duan777", 5, 2000, 4000),
                new WeaponForgeRecipe("骨玉权杖", "@duan08", "@duan8", "@duanA8", "@duanA8A", "@duan88", "@duan888", 5, 2000, 4000),
                new WeaponForgeRecipe("龙纹剑", "@duan09", "@duan9", "@duanA9", "@duanA9A", "@duan99", "@duan999", 5, 2000, 4000)
            };

            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("我可以为你铸造以下终级武器：[<免费铸造，无须元宝>]");
                dialog.Say("<裁决之杖/@duan07>         <怒斩/@duan01>         <屠龙/@duan04>");
                dialog.Say("<骨玉权杖/@duan08>         <龙牙/@duan02>         <嗜魂法杖/@duan05>");
                dialog.Say("<龙纹剑/@duan09>           <无极棍/@duan03>       <逍遥扇/@duan06>");
                dialog.Say("<离开/@exit>                                您当前金刚石数量：" + context.Api.GetGameDiamond(player));
                return true;
            });

            foreach (var recipe in recipes)
            {
                RegisterWeaponForgeRecipe(npc, recipe);
            }

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterWeaponForgeRecipe(NpcFileRegistry npc, WeaponForgeRecipe recipe)
        {
            MarketShopCommon.RegisterRawPage(npc, recipe.MenuPageKey,
                "　",
                "请选择铸造方式：",
                "<[运气铸造]/" + recipe.LuckPageKey + "> -- 成功率最高65% 需要" + recipe.LuckDiamondCost + "金刚石",
                "<[实力铸造]/" + recipe.SurePageKey + "> -- 成功率100% 需要" + recipe.SureDiamondCost + "金刚石",
                "<返回/@main>");

            MarketShopCommon.RegisterRawPage(npc, recipe.SurePageKey,
                "　",
                "铸造" + recipe.ItemName + "需要以下材料：",
                "金矿" + recipe.OreCount + "块+银矿" + recipe.OreCount + "块+" + recipe.SureDiamondCost + "颗金刚石      <成功率：100%>",
                "※<开始铸造/" + recipe.SureActionKey + ">※",
                "<返回/@main>");

            MarketShopCommon.RegisterRawPage(npc, recipe.LuckPageKey,
                "铸造" + recipe.ItemName + "需要以下步骤与材料：",
                "1：金矿" + recipe.OreCount + "块+银矿" + recipe.OreCount + "块+" + recipe.LuckDiamondCost + "颗金刚石  <铸造--" + recipe.ItemName + "半成品>",
                "※<开始铸造/" + recipe.HalfActionKey + ">※",
                "2：" + recipe.ItemName + "半成品（拿在手中）+金条1根+祝福油  <铸造--" + recipe.ItemName + ">",
                "※<开始铸造/" + recipe.FinishActionKey + ">※",
                "3：<试刀> 基础成功率20% 每多放一瓶祝福油成功率增加1%   <返回/@main>");

            npc.Page(recipe.SureActionKey, (context, player, call, dialog) =>
            {
                if (!HasWeaponForgeBaseMaterials(context, player, recipe.OreCount, recipe.SureDiamondCost))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                if (!TakeWeaponForgeBaseMaterials(context, player, recipe.OreCount, recipe.SureDiamondCost))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                context.Api.GiveItem(player, recipe.ItemName, 1);
                context.Api.GlobalMessage("[" + player.m_sCharName + "]-在苍月武器店内成功打造出一把[" + recipe.ItemName + "]", MsgColor.Red, MsgType.System);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });

            npc.Page(recipe.HalfActionKey, (context, player, call, dialog) =>
            {
                if (!HasWeaponForgeBaseMaterials(context, player, recipe.OreCount, recipe.LuckDiamondCost))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                if (!TakeWeaponForgeBaseMaterials(context, player, recipe.OreCount, recipe.LuckDiamondCost))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                context.Api.GiveCustomNamedItem(player, recipe.ItemName, 1, "[!]" + recipe.ItemName);
                context.Api.MessageBox(player, "请将半成品拿在手中进行下一步铸造");
                return true;
            });

            npc.Page(recipe.FinishActionKey, (context, player, call, dialog) =>
            {
                var halfItemName = "[!]" + recipe.ItemName;
                if (player == null
                    || !context.Api.HasItem(player, "金条", 1)
                    || !context.Api.HasItem(player, "祝福油", 1)
                    || !context.Api.HasEquippedItem(player, Grobal2.U_WEAPON, halfItemName))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                if (!context.Api.TakeItem(player, "金条", 1)
                    || context.Api.TakeItemUpTo(player, "祝福油", 46) <= 0
                    || !context.Api.TakeEquippedItem(player, Grobal2.U_WEAPON, halfItemName))
                {
                    context.Api.MessageBox(player, "缺少铸造条件");
                    return true;
                }

                var trialValue = context.Api.RandomDValue(player, 4, 2) + 1;
                context.Api.GiveItemWithValue(player, recipe.ItemName, 1, 10, trialValue);
                context.Api.LocalMessage(player, "提示：铸造成功！请试刀！", MsgColor.Green, MsgType.Say);
                context.Api.GlobalMessage("[" + player.m_sCharName + "]-在苍月武器店内打造出一把[" + recipe.ItemName + "]-祝TA试刀成功！", MsgColor.Red, MsgType.System);
                return true;
            });
        }

        private static bool HasWeaponForgeBaseMaterials(ScriptContext context, TPlayObject player, int oreCount, int diamondCost)
        {
            return player != null
                && context.Api.HasItem(player, "金矿", oreCount)
                && context.Api.HasItem(player, "银矿", oreCount)
                && context.Api.CheckGameDiamond(player, ">=", diamondCost);
        }

        private static bool TakeWeaponForgeBaseMaterials(ScriptContext context, TPlayObject player, int oreCount, int diamondCost)
        {
            return player != null
                && context.Api.TakeItem(player, "金矿", oreCount)
                && context.Api.TakeItem(player, "银矿", oreCount)
                && context.Api.TakeGameDiamond(player, diamondCost) == diamondCost;
        }

        private sealed class WeaponForgeRecipe
        {
            public WeaponForgeRecipe(
                string itemName,
                string menuPageKey,
                string luckPageKey,
                string surePageKey,
                string sureActionKey,
                string halfActionKey,
                string finishActionKey,
                int oreCount,
                int luckDiamondCost,
                int sureDiamondCost)
            {
                ItemName = itemName;
                MenuPageKey = menuPageKey;
                LuckPageKey = luckPageKey;
                SurePageKey = surePageKey;
                SureActionKey = sureActionKey;
                HalfActionKey = halfActionKey;
                FinishActionKey = finishActionKey;
                OreCount = oreCount;
                LuckDiamondCost = luckDiamondCost;
                SureDiamondCost = sureDiamondCost;
            }

            public string ItemName { get; }
            public string MenuPageKey { get; }
            public string LuckPageKey { get; }
            public string SurePageKey { get; }
            public string SureActionKey { get; }
            public string HalfActionKey { get; }
            public string FinishActionKey { get; }
            public int OreCount { get; }
            public int LuckDiamondCost { get; }
            public int SureDiamondCost { get; }
        }

        private static void RegisterHonorMedal(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/功能NPC/勋章-0146";
            var npc = registry.Npcs.For(npcFileName);

            MarketShopCommon.RegisterRawPage(npc, "@main",
                "声望可以用来兑换荣誉勋章，荣誉越高勋章的起点也越高。",
                "1级荣誉勋章需要80点声望，2级需要160点，3级需要240点。",
                "4级荣誉勋章需要240点声望，并且要携带对应的装备。",
                "<兑换荣誉勋章/@xun1>",
                "<勋章升级/@xun2>",
                "<查询当前声望/@xun3>",
                "<离开/@exit>");

            MarketShopCommon.RegisterRawPage(npc, "@xun1",
                "<兑换[1级勋章]/@zhi1>",
                "<兑换[2级勋章]/@zhi2>",
                "<兑换[3级勋章]/@zhi3>",
                "<兑换[4级勋章]/@zhi4>",
                "<返回/@main>");

            MarketShopCommon.RegisterRawPage(npc, "@zhi1",
                "请选择你要兑换的荣誉勋章：",
                "<荣誉勋章11号/@11> 80声望   <荣誉勋章12号/@12> 80声望",
                "<荣誉勋章13号/@13> 80声望   <荣誉勋章14号/@14> 80声望",
                "<荣誉勋章15号/@15> 80声望",
                "<返回/@xun1>");

            MarketShopCommon.RegisterRawPage(npc, "@zhi2",
                "请选择你要兑换的荣誉勋章：",
                "<荣誉勋章21号/@21> 160声望   <荣誉勋章22号/@22> 160声望",
                "<荣誉勋章23号/@23> 160声望   <荣誉勋章24号/@24> 160声望",
                "<荣誉勋章25号/@25> 160声望",
                "<返回/@xun1>");

            MarketShopCommon.RegisterRawPage(npc, "@zhi3",
                "请选择你要兑换的荣誉勋章：",
                "<荣誉勋章31号/@31> 240声望   <荣誉勋章32号/@32> 240声望",
                "<荣誉勋章33号/@33> 240声望   <荣誉勋章34号/@34> 240声望",
                "<荣誉勋章35号/@35> 240声望",
                "<返回/@xun1>");

            MarketShopCommon.RegisterRawPage(npc, "@zhi4",
                "请选择你要兑换的荣誉勋章：",
                "<荣誉勋章41号/@41> 240声望+阎罗手套",
                "<荣誉勋章42号/@42> 240声望+黑铁头盔",
                "<荣誉勋章43号/@43> 240声望+力量戒指",
                "<荣誉勋章44号/@44> 240声望+紫碧螺",
                "<荣誉勋章45号/@45> 240声望+泰坦戒指",
                "<返回/@xun1>");

            MarketShopCommon.RegisterRawPage(npc, "@xun2",
                "4级荣誉勋章可以继续升级，对应不同勋章会提升不同属性。",
                "每次升级消耗20点声望，成功率大约是1/15。",
                "<升级[荣誉勋章41号]/@S41>  <升级[荣誉勋章42号]/@S42>  <查询勋章升级次数/@chacha>",
                "<升级[荣誉勋章43号]/@S43>  <升级[荣誉勋章44号]/@S44>  <升级[荣誉勋章45号]/@S45>",
                "<返回/@main>");

            npc.Page("@xun3", (context, player, call, dialog) =>
            {
                dialog.Say("你的当前声望：" + context.Api.GetCredit(player) + "点");
                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@chacha", (context, player, call, dialog) =>
            {
                if (player == null)
                {
                    return true;
                }

                if (!context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND))
                {
                    context.Api.MessageBox(player, "请先佩戴勋章后再查询");
                    return true;
                }

                var upgradeCount = context.Api.GetEquippedItemValue(player, Grobal2.U_RIGHTHAND, 10);
                if (upgradeCount <= 0)
                {
                    context.Api.MessageBox(player, "当前勋章尚未升级");
                    return true;
                }

                if (upgradeCount >= 30)
                {
                    context.Api.MessageBox(player, "当前勋章已经不能再升级");
                    return true;
                }

                context.Api.MessageBox(player, "当前勋章已经升级：" + upgradeCount + "次");
                return true;
            });

            RegisterHonorMedalExchangePage(npc, "@11", "荣誉勋章11号", 80u);
            RegisterHonorMedalExchangePage(npc, "@12", "荣誉勋章12号", 80u);
            RegisterHonorMedalExchangePage(npc, "@13", "荣誉勋章13号", 80u);
            RegisterHonorMedalExchangePage(npc, "@14", "荣誉勋章14号", 80u);
            RegisterHonorMedalExchangePage(npc, "@15", "荣誉勋章15号", 80u);

            RegisterHonorMedalExchangePage(npc, "@21", "荣誉勋章21号", 160u);
            RegisterHonorMedalExchangePage(npc, "@22", "荣誉勋章22号", 160u);
            RegisterHonorMedalExchangePage(npc, "@23", "荣誉勋章23号", 160u);
            RegisterHonorMedalExchangePage(npc, "@24", "荣誉勋章24号", 160u);
            RegisterHonorMedalExchangePage(npc, "@25", "荣誉勋章25号", 160u);

            RegisterHonorMedalExchangePage(npc, "@31", "荣誉勋章31号", 240u);
            RegisterHonorMedalExchangePage(npc, "@32", "荣誉勋章32号", 240u);
            RegisterHonorMedalExchangePage(npc, "@33", "荣誉勋章33号", 240u);
            RegisterHonorMedalExchangePage(npc, "@34", "荣誉勋章34号", 240u);
            RegisterHonorMedalExchangePage(npc, "@35", "荣誉勋章35号", 240u);

            RegisterHonorMedalExchangePage(npc, "@41", "荣誉勋章41号", 240u, "阎罗手套");
            RegisterHonorMedalExchangePage(npc, "@42", "荣誉勋章42号", 240u, "黑铁头盔");
            RegisterHonorMedalExchangePage(npc, "@43", "荣誉勋章43号", 240u, "力量戒指");
            RegisterHonorMedalExchangePage(npc, "@44", "荣誉勋章44号", 240u, "紫碧螺");
            RegisterHonorMedalExchangePage(npc, "@45", "荣誉勋章45号", 240u, "泰坦戒指");

            RegisterHonorMedalUpgradePage(npc, "@S41", "荣誉勋章41号", 0);
            RegisterHonorMedalUpgradePage(npc, "@S42", "荣誉勋章42号", 1);
            RegisterHonorMedalUpgradePage(npc, "@S43", "荣誉勋章43号", 2);
            RegisterHonorMedalUpgradePage(npc, "@S44", "荣誉勋章44号", 3);
            RegisterHonorMedalUpgradePage(npc, "@S45", "荣誉勋章45号", 4);
            RegisterHonorMedalUpgradePage(npc, "@S41X", "荣誉勋章41号", 0);
            RegisterHonorMedalUpgradePage(npc, "@S42X", "荣誉勋章42号", 1);
            RegisterHonorMedalUpgradePage(npc, "@S43X", "荣誉勋章43号", 2);
            RegisterHonorMedalUpgradePage(npc, "@S44X", "荣誉勋章44号", 3);
            RegisterHonorMedalUpgradePage(npc, "@S45X", "荣誉勋章45号", 4);

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterHonorMedalExchangePage(NpcFileRegistry npc, string pageKey, string medalName, uint requiredCredit, string requiredItemName = null)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (player == null)
                {
                    return true;
                }

                if (!context.Api.CheckCredit(player, ">=", requiredCredit))
                {
                    context.Api.MessageBox(player, "你的声望不够，无法兑换该荣誉勋章");
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(requiredItemName) && !context.Api.HasItem(player, requiredItemName, 1))
                {
                    context.Api.MessageBox(player, "你还缺少" + requiredItemName + "，无法兑换4级荣誉勋章");
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(requiredItemName) && !context.Api.TakeItem(player, requiredItemName, 1))
                {
                    context.Api.MessageBox(player, "装备扣除失败，请稍后再试");
                    return true;
                }

                if (context.Api.TakeCredit(player, requiredCredit) != requiredCredit)
                {
                    context.Api.MessageBox(player, "声望扣除失败，请稍后再试");
                    return true;
                }

                context.Api.GiveItem(player, medalName, 1);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void RegisterHonorMedalUpgradePage(NpcFileRegistry npc, string pageKey, string medalName, int upgradeValueIndex)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (player == null)
                {
                    return true;
                }

                if (!context.Api.HasEquippedItem(player, Grobal2.U_RIGHTHAND))
                {
                    context.Api.MessageBox(player, "请先佩戴勋章后再来升级");
                    return true;
                }

                if (!context.Api.IsEquippedItem(player, Grobal2.U_RIGHTHAND, medalName))
                {
                    context.Api.MessageBox(player, "请佩戴对应的荣誉勋章后再来升级");
                    return true;
                }

                if (context.Api.GetEquippedItemValue(player, Grobal2.U_RIGHTHAND, upgradeValueIndex) >= 4)
                {
                    context.Api.MessageBox(player, "当前勋章的这项属性已经不能再提升了");
                    return true;
                }

                if (context.Api.GetEquippedItemValue(player, Grobal2.U_RIGHTHAND, 10) >= 30)
                {
                    context.Api.MessageBox(player, "当前勋章已经不能再升级了");
                    return true;
                }

                if (!context.Api.CheckCredit(player, ">=", 20u))
                {
                    context.Api.MessageBox(player, "你的声望不足，升级一次需要20点声望");
                    return true;
                }

                if (context.Api.TakeCredit(player, 20u) != 20u)
                {
                    context.Api.MessageBox(player, "声望扣除失败，请稍后再试");
                    return true;
                }

                if (context.Api.RandomDValue(player, 3, 15) == 1)
                {
                    context.Api.IncrementEquippedItemValue(player, Grobal2.U_RIGHTHAND, upgradeValueIndex);
                    context.Api.IncrementEquippedItemValue(player, Grobal2.U_RIGHTHAND, 10);
                    context.Api.LocalMessage(player, "提示：你的荣誉勋章升级成功", MsgColor.Green, MsgType.Say);
                }
                else
                {
                    context.Api.IncrementEquippedItemValue(player, Grobal2.U_RIGHTHAND, 10);
                    context.Api.LocalMessage(player, "提示：你的荣誉勋章升级失败", MsgColor.Red, MsgType.Say);
                }

                return true;
            });
        }

        private static void RegisterGuarantee(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "记忆传奇-官方免费担保",
                "请按照要求操作，操作完成后即可返回游戏",
                "<确认完毕-返回游戏/@hui>");

            npc.Page("@hui", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 88) == 0)
                {
                    context.Api.IncrementMValue(player, 88, 1);
                    context.Api.GiveItem(player, "回城卷", 1);
                    context.Api.CloseNpcDialog(player, call);
                    context.Api.LocalMessage(player, "[提示]：回城卷发放完毕！", MsgColor.Green, MsgType.Say);
                    return true;
                }

                context.Api.Kick(player);
                return true;
            });
        }

        private static void RegisterUnknownPalaceGuide(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "未知暗殿，神秘莫测，里面的<神秘装备>更是属性多变",
                "我可以让你进去,但可不是免费的哦！",
                "进入条件：10000金币",
                "<进入未知暗殿/@ad>");

            npc.Page("@ad", (context, player, call, dialog) =>
            {
                if (context.Api.CheckGold(player, ">=", 10000) && context.Api.TakeGold(player, 10000) == 10000)
                {
                    context.Api.Teleport(player, "M001", 0, 0);
                    return true;
                }

                context.Api.MessageBox(player, "你需要提供10000金币的传送费用！！！");
                return true;
            });
        }

        private static void RegisterBlank(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@main");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterPrison(NpcFileRegistry npc)
        {
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("<本服禁止乱喊乱骂，煽动玩家，使用辅助工具、外挂...等一切>");
                dialog.Say("<破坏行为！只为给大家创造一个绿色的游戏环境！>");
                dialog.Say("<请自觉遵守游戏规则，权衡利弊，不要图一时之快，因小事大！>");
                dialog.Say("<你被收监的原因可能是：使用外挂、开加速、使用脱机等破坏游戏行为>");
                dialog.Say("<请在冷静后点击1000次保证获得释放，如果有异议请联系客服>");
                dialog.Say("<[保证不再做出任何破坏游戏的行为，如有违反甘愿被永久收监]/@cuo>");
                dialog.Say("已点击 " + context.Api.GetMValue(player, 9) + " 次 小退重计");
                return true;
            });

            npc.Page("@cuo", (context, player, call, dialog) =>
            {
                if (context.Api.GetMValue(player, 9) >= 1000)
                {
                    context.Api.Teleport(player, "3", 330, 330);
                    return true;
                }

                context.Api.IncrementMValue(player, 9, 1);
                context.Api.Goto(dialog, "@main");
                return true;
            });
        }

        private static void RegisterCombatTestNpc(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/功能NPC/比武-GA2";
            var npc = registry.Npcs.For(npcFileName);

            registry.RegisterNpcShop(new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Storage | NpcShopServices.BuyBack));

            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "内部脚本测试NPC",
                "<给装备/@AA>   <加持久/@BB>   <测试/@re2>",
                "<回城/@hui>   <保管/@storage>东西   <找回/@getback>东西",
                "<COLOR=clRed ■红> <COLOR=clLime ■绿> <COLOR=clYellow ■黄> <COLOR=clBlue ■蓝> <COLOR=clFuchsia ■紫> <COLOR=clAqua ■浅绿> <COLOR=clSkyBlue ■天蓝>");

            MarketShopCommon.RegisterRawPage(npc, "@storage", "需要保管什么东西？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@getback", "请看目录决定找什么东西。", "<返 回/@Main>");

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@re2");
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");

            npc.Page("@BB", (context, player, call, dialog) =>
            {
                var items = context.Api.GetBagItems(player)
                    .Where(item => item.DuraMax > 0 && item.DuraMax < ushort.MaxValue)
                    .ToArray();

                if (items.Length == 0)
                {
                    dialog.Say("　");
                    dialog.Say("背包中没有可增加持久的物品。");
                    dialog.Say("<返回/@main>");
                    return true;
                }

                dialog.Say("　");
                dialog.Say("请选择要增加持久的背包物品：");
                for (var i = 0; i < items.Length; i++)
                {
                    var item = items[i];
                    dialog.Say("<" + item.ItemName + " " + item.Dura + "/" + item.DuraMax + "/@UPGRADEDLGITEM(" + item.MakeIndex + ")>");
                    if (i >= 19)
                    {
                        dialog.Say("背包物品较多，只显示前20件可处理物品。");
                        break;
                    }
                }

                dialog.Say("<返回/@main>");
                return true;
            });

            npc.Page("@UPGRADEDLGITEM", (context, player, call, dialog) =>
            {
                context.Api.Goto(dialog, "@BB");
                return true;
            });

            npc.Page("@UPGRADEDLGITEM()", (context, player, call, dialog) =>
            {
                var makeIndex = call.Args.Count > 0 && int.TryParse(call.Args[0], out var parsedMakeIndex)
                    ? parsedMakeIndex
                    : 0;
                if (makeIndex <= 0 || !context.Api.IncreaseBagItemDuraMax(player, makeIndex, 1000))
                {
                    context.Api.MessageBox(player, "加持久失败，请确认该物品仍在背包中且可增加持久。");
                    return true;
                }

                context.Api.CloseNpcDialog(player, call);
                context.Api.LocalMessage(player, "成功", MsgColor.Green, MsgType.Hint);
                return true;
            });

            npc.Page("@hui", (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, "3", 330, 330);
                return true;
            });

            npc.Page("@AA", (context, player, call, dialog) =>
            {
                if (player == null)
                {
                    return true;
                }

                context.Api.ClearDisableSendMsg(player);
                context.Api.ChangeLevel(player, 41);
                context.Api.GiveGold(player, 500000);

                CombatTestKit kit;
                if (context.Api.CheckJob(player, "Warrior"))
                {
                    kit = WarriorCombatTestKit;
                }
                else if (context.Api.CheckJob(player, "Taoist"))
                {
                    kit = TaoistCombatTestKit;
                }
                else if (context.Api.CheckJob(player, "Wizard"))
                {
                    kit = WizardCombatTestKit;
                }
                else
                {
                    context.Api.MessageBox(player, "当前职业无法领取测试装备。");
                    return true;
                }

                GiveCombatTestKit(context, player, kit);
                context.Api.LocalMessage(player, "测试装备、金币、元宝券、等级和技能已发放。", MsgColor.Green, MsgType.Hint);
                context.Api.CloseNpcDialog(player, call);
                return true;
            });
        }

        private static void GiveCombatTestKit(ScriptContext context, TPlayObject player, CombatTestKit kit)
        {
            for (var i = 0; i < kit.Items.Length; i++)
            {
                var item = kit.Items[i];
                if (!context.Api.GiveItem(player, item.Name, item.Count))
                {
                    context.Api.LocalMessage(player, "测试物品发放失败：" + item.Name + " x" + item.Count, MsgColor.Red, MsgType.Hint);
                }
            }

            for (var i = 0; i < kit.Skills.Length; i++)
            {
                if (!context.Api.GiveSkill(player, kit.Skills[i], 3))
                {
                    context.Api.LocalMessage(player, "测试技能发放失败：" + kit.Skills[i], MsgColor.Red, MsgType.Hint);
                }
            }
        }

        private static readonly CombatTestKit WarriorCombatTestKit = new CombatTestKit(
            new[]
            {
                new CombatTestItem("100元宝", 1),
                new CombatTestItem("炼狱", 1),
                new CombatTestItem("死神手套", 2),
                new CombatTestItem("龙之戒指", 2),
                new CombatTestItem("珊瑚戒指", 2),
                new CombatTestItem("道士头盔", 1),
                new CombatTestItem("幽灵项链", 1),
                new CombatTestItem("战神盔甲(男)", 1),
                new CombatTestItem("战神盔甲(女)", 1),
                new CombatTestItem("攻击神水", 1),
                new CombatTestItem("强效太阳包", 10)
            },
            new[] { "基本剑术", "攻杀剑术", "刺杀剑术", "半月弯刀", "野蛮冲撞", "烈火剑法" });

        private static readonly CombatTestKit TaoistCombatTestKit = new CombatTestKit(
            new[]
            {
                new CombatTestItem("100元宝", 1),
                new CombatTestItem("银蛇", 1),
                new CombatTestItem("道士手镯", 2),
                new CombatTestItem("铂金戒指", 2),
                new CombatTestItem("降妖除魔戒指", 2),
                new CombatTestItem("道士头盔", 1),
                new CombatTestItem("竹笛", 1),
                new CombatTestItem("天珠项链", 1),
                new CombatTestItem("灵魂战衣(男)", 1),
                new CombatTestItem("灵魂战衣(女)", 1),
                new CombatTestItem("幽灵战衣(男)", 1),
                new CombatTestItem("幽灵战衣(女)", 1),
                new CombatTestItem("道力神水", 1),
                new CombatTestItem("强效太阳包", 10),
                new CombatTestItem("护身符", 5),
                new CombatTestItem("灰色药粉", 1),
                new CombatTestItem("黄色药粉", 1)
            },
            new[] { "治愈术", "精神力战法", "施毒术", "灵魂火符", "召唤骷髅", "隐身术", "集体隐身术", "幽灵盾", "神圣战甲术", "心灵启示", "困魔咒", "群体治疗术", "召唤神兽" });

        private static readonly CombatTestKit WizardCombatTestKit = new CombatTestKit(
            new[]
            {
                new CombatTestItem("100元宝", 1),
                new CombatTestItem("魔杖", 1),
                new CombatTestItem("黑檀手镯", 2),
                new CombatTestItem("魔法手镯", 2),
                new CombatTestItem("降妖除魔戒指", 2),
                new CombatTestItem("红宝石戒指", 2),
                new CombatTestItem("道士头盔", 1),
                new CombatTestItem("放大镜", 1),
                new CombatTestItem("生命项链", 1),
                new CombatTestItem("魔法长袍(男)", 1),
                new CombatTestItem("魔法长袍(女)", 1),
                new CombatTestItem("恶魔长袍(男)", 1),
                new CombatTestItem("恶魔长袍(女)", 1),
                new CombatTestItem("魔力神水", 1),
                new CombatTestItem("强效太阳包", 10)
            },
            new[] { "火球术", "抗拒火环", "诱惑之光", "地狱火", "雷电术", "瞬息移动", "大火球", "爆裂火焰", "疾光电影", "火墙", "地狱雷光", "魔法盾", "圣言术", "冰咆哮" });

        private sealed class CombatTestKit
        {
            public CombatTestKit(CombatTestItem[] items, string[] skills)
            {
                Items = items ?? Array.Empty<CombatTestItem>();
                Skills = skills ?? Array.Empty<string>();
            }

            public CombatTestItem[] Items { get; }
            public string[] Skills { get; }
        }

        private sealed class CombatTestItem
        {
            public CombatTestItem(string name, int count)
            {
                Name = name ?? string.Empty;
                Count = count;
            }

            public string Name { get; }
            public int Count { get; }
        }

        private static void RegisterGuildBattle(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "行会战争专用地图，PK不红名，死亡掉装备！",
                "<行会战地图一(随机√ 小退√)>   <集结点>：<上点/@dian1>  <下点/@dian2>",
                "<行会战地图二(随机× 小退√)>   <集结点>：<上点/@dian3>  <下点/@dian4>  <左点/@dian5>  <右点/@dian6>",
                "<行会争霸地图(随机× 小退×)>   <集结点>：<上点/@dian7>  <下点/@dian8>  <随机点/@dian9>",
                "<离开/@exit>");

            RegisterGuildBattleTeleport(npc, "@dian1", "f003", 20, 23);
            RegisterGuildBattleTeleport(npc, "@dian2", "f003", 80, 63);
            RegisterGuildBattleTeleport(npc, "@dian3", "f005", 12, 14);
            RegisterGuildBattleTeleport(npc, "@dian4", "f005", 87, 88);
            RegisterGuildBattleTeleport(npc, "@dian5", "f005", 10, 87);
            RegisterGuildBattleTeleport(npc, "@dian6", "f005", 85, 14);
            RegisterGuildBattleTeleport(npc, "@dian7", "ZM6", 10, 12);
            RegisterGuildBattleTeleport(npc, "@dian8", "ZM6", 36, 38);
            RegisterGuildBattleTeleport(npc, "@dian9", "ZM6", 0, 0);
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }

        private static void RegisterGuildBattleTeleport(NpcFileRegistry npc, string pageKey, string mapName, int x, int y)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (context.Api.HasGuild(player) && context.Api.CheckLevel(player, ">", 34))
                {
                    context.Api.Teleport(player, mapName, x, y);
                    return true;
                }

                context.Api.MessageBox(player, "35级以下无行会人员禁止进入！");
                return true;
            });
        }

        private static void RegisterGuildDomination(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                "行会争霸规则：地图内所有人均为同一行会即可占领",
                "<宣布占领[行会争霸地图]/@zhan>    <[10元宝一次 全区提示]>",
                "<关闭/@exit>");

            npc.Page("@zhan", (context, player, call, dialog) =>
            {
                if (!context.Api.IsSameGuildOnMap(player, "ZM6"))
                {
                    context.Api.MessageBox(player, "地图内还有其他行会成员！");
                    return true;
                }

                if (!context.Api.CheckGameGold(player, ">", 9) || context.Api.TakeGameGold(player, 10) != 10)
                {
                    context.Api.MessageBox(player, "你的元宝已不足，请及时充值！");
                    return true;
                }

                var guildName = player?.m_MyGuild?.sGuildName ?? string.Empty;
                context.Api.GlobalMessage("(*) [行会争霸地图]已被【" + guildName + "】占领!!!", MsgColor.Red, MsgType.System);
                context.Api.Goto(dialog, "@main");
                return true;
            });

            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }
    }
}
