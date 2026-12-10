using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/teleporter-shops")]
    public sealed class TeleporterShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterTeleporterSet(registry, "Market_Def/传送员", includeManorHighInfo: true, includeClosedPlaceholders: true);
            RegisterTeleporterSet(registry, "Market_Def/传送员◆幻境", includeManorHighInfo: false, includeClosedPlaceholders: false);
        }

        private static void RegisterTeleporterSet(
            ScriptRegistry registry,
            string root,
            bool includeManorHighInfo,
            bool includeClosedPlaceholders)
        {
            RegisterBiQiTeleporter(registry.Npcs.For(root + "/比奇省传送员-0"));
            RegisterMengZhongTeleporter(registry.Npcs.For(root + "/盟重省传送员-3"));
            RegisterFengMoTeleporter(registry.Npcs.For(root + "/封魔谷传送员-4"));
            RegisterBaiRiMenTeleporter(registry.Npcs.For(root + "/白日门传送员-11"));
            RegisterCangYueTeleporter(registry.Npcs.For(root + "/苍月岛传送员-5"));
            RegisterManor(registry, root + "/庄园-GA0", includeManorHighInfo);
            RegisterBaiRiMenGuest(registry.Npcs.For(root + "/来客-D701"), includeClosedPlaceholders);
            RegisterSimplePassage(registry.Npcs.For(root + "/进白日门-1"), "年轻的勇士，你想进入白日门吗？", "去[白日门]", "@br", "11", 47, 477);
            RegisterSimplePassage(registry.Npcs.For(root + "/出白日门-11"), "年轻的勇士，你想进入沃玛森林吗？", "去[沃玛森林]", "@wo", "1", 47, 34);
            RegisterSimplePassage(registry.Npcs.For(root + "/进封魔-1"), "年轻的勇士，你想进入封魔谷吗？", "去[封魔谷]", "@fe", "4", 448, 190);
            RegisterSimplePassage(registry.Npcs.For(root + "/出封魔-4"), "年轻的勇士，你想进入沃玛森林吗？", "去[沃玛森林]", "@wo", "1", 54, 167);

            if (includeClosedPlaceholders)
            {
                RegisterClosedPage(registry.Npcs.For(root + "/进白日门-1"), "@br◆", "白日门尚未开放");
                RegisterClosedPage(registry.Npcs.For(root + "/进封魔-1"), "@fe◆", "封魔谷尚未开放");
            }

            RegisterExitPages(registry, root);
        }

        private static void RegisterBiQiTeleporter(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "亲爱的玩家：<$USERNAME>，欢迎来到[<$SERVERNAME>]",
                "<去[庄园]/@zhuangyuan>                      <挑战[幻境]/@huanjing>",
                "<去[毒蛇山谷]/@du>",
                "<去[白日门]/@bai>",
                "<去[封魔谷]/@feng>",
                "<去[真爱质询屋]/@zhenai>",
                "<[游戏命令]/@cha>查询                     ※ <开区人民币奖励设置/@jiangli> ※");
            RegisterGameCommandPage(npc);
            RegisterHuanJingPages(npc);
            RegisterManorEnter(npc, returnToBiQi: true);
            RegisterTrueLove(npc, returnToBiQi: true);
            RegisterPaidTeleport(npc, "@du", 1000, "2", 416, 564, "金币不足");
            RegisterTeleport(npc, "@bai", "11", 136, 368);
            RegisterTeleport(npc, "@feng", "4", 241, 202);
            RegisterRewardPages(npc);
            RegisterClosedPage(npc, "@bai◆", "本地图尚未开放\\　\\具体开放时间请留意游戏内公告");
            RegisterClosedPage(npc, "@feng◆", "本地图尚未开放\\　\\具体开放时间请留意游戏内公告");
        }

        private static void RegisterMengZhongTeleporter(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "这座土城是盟重省经济与文化的集散地，古代石墓就位于土城中心",
                "土城的东北方向就是著名的权力之城--沙巴克",
                "<去[庄园]/@zhuangyuan>                      <挑战[幻境]/@huanjing>",
                "<去[商店]/@shangdian>",
                "<去[苍月岛]/@cangyue>",
                "<去[真爱质询屋]/@zhenai>",
                "<[游戏命令]/@cha>查询                     ※ <开区人民币奖励设置/@jiangli> ※");
            RegisterGameCommandPage(npc);
            RegisterHuanJingPages(npc);
            RegisterManorEnter(npc, returnToBiQi: false);
            RegisterTrueLove(npc, returnToBiQi: false);
            RegisterTeleport(npc, "@cangyue", "5", 141, 333);
            RegisterMengZhongShopPortal(npc);
            RegisterRewardPages(npc);
            RegisterClosedPage(npc, "@cangyue◆", "本地图尚未开放\\　\\具体开放时间请留意游戏内公告");
        }

        private static void RegisterFengMoTeleporter(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "亲爱的玩家：<$USERNAME>，你想去哪呢？",
                "这里可是三英雄当年压制众魔，并将他们进行封印的峡谷",
                "城里城外都充满恶魔，危险重重，年轻人，你可要小心那！",
                "我将为您提供城市之间的传送服务",
                "<去[庄园]/@zhuangyuan>                      <挑战[幻境]/@huanjing>",
                "<向[比奇省]移动/@goBQ>",
                "<离 开/@exit>");
            RegisterTeleport(npc, "@goBQ", "0", 331, 269);
            RegisterManorEnter(npc, returnToBiQi: true);
            RegisterHuanJingPages(npc);
        }

        private static void RegisterBaiRiMenTeleporter(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "三英雄时代被打败的赤月恶魔卷土重来，阴森黑暗的巢穴中",
                "时时刻刻发出令人毛骨悚然的吼叫之声！",
                "我可以将你送回你来的地方",
                "<进入[庄园]/@zhuangyuan>                      <挑战[幻境]/@huanjing>",
                "<回到[比奇]/@goBQ>",
                "<离 开/@exit>");
            RegisterManorEnter(npc, returnToBiQi: true);
            RegisterTeleport(npc, "@goBQ", "0", 331, 269);
            RegisterHuanJingPages(npc);
        }

        private static void RegisterCangYueTeleporter(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "亲爱的玩家：<$USERNAME>，欢迎来到[<$SERVERNAME>]",
                "我将为您提供城市之间的传送服务",
                "<进入[庄园]/@zhuangyuan>                      <挑战[幻境]/@huanjing>",
                "<回到[土城]/@goMZS>",
                "<离 开/@exit>");
            RegisterTeleport(npc, "@goMZS", "3", 330, 330);
            RegisterManorEnter(npc, returnToBiQi: false);
            RegisterHuanJingPages(npc);
        }

        private static void RegisterManor(ScriptRegistry registry, string npcFileName, bool includeHighInfo)
        {
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: Array.Empty<int>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Storage | NpcShopServices.BuyBack,
                priceRate: 100));

            var npc = registry.Npcs.For(npcFileName);
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say(includeHighInfo
                    ? "欢迎来到庄园，在这里你可以使用<摆摊>功能 命令：@离线摆摊"
                    : "欢迎来到庄园，在这里你可以使用<摆摊>功能");
                if (includeHighInfo)
                {
                    dialog.Say("<保管/@storage>东西                              <≮最高人物信息≯/@info>");
                }
                else
                {
                    dialog.Say("<保管/@storage>东西");
                }

                dialog.Say("<找回/@getback>东西");
                dialog.Say("<[返回玛法大陆]/@goback>");
                dialog.Say("<A区(超级装备)/@A>   <B区(高级装备)/@B>   <C区(普通装备)/@C>   为方便交易");
                dialog.Say("<D区(矿石药品)/@D>   <E区(元宝金币)/@E>   <F区(其他物品)/@F>   请分区摆摊");
                return true;
            });

            if (includeHighInfo)
            {
                RegisterHighInfoPages(npc);
            }

            MarketShopCommon.RegisterRawPage(npc, "@storage", "需要保管什么东西？", "<返 回/@Main>");
            MarketShopCommon.RegisterRawPage(npc, "@getback", "请看目录决定找什么东西。", "<返 回/@Main>");
            npc.Page("@goback", (context, player, call, dialog) =>
            {
                if (context.Api.GetFlag(player, 168))
                {
                    context.Api.Teleport(player, "0", 333, 268);
                    return true;
                }

                context.Api.Teleport(player, "3", 330, 330);
                return true;
            });
            RegisterTeleport(npc, "@A", "GA0", 55, 57);
            RegisterTeleport(npc, "@B", "GA0", 83, 61);
            RegisterTeleport(npc, "@C", "GA0", 61, 83);
            RegisterTeleport(npc, "@D", "GA0", 102, 82);
            RegisterTeleport(npc, "@E", "GA0", 82, 102);
            RegisterTeleport(npc, "@F", "GA0", 116, 121);
        }

        private static void RegisterHighInfoPages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@info",
                "　",
                "<[最高等级]/@HDJ>    <[最高攻击]/@HGJ>    <[最高魔法]/@HMF>    <[最高道术]/@HDS>",
                "<返回/@main>          注：<最高信息只针对当前在线人物进行统计>");
            MarketShopCommon.RegisterRawPage(npc, "@HDS", "当前最高道术：", "<$HIGHSCINFO>", "<返回/@info>");
            MarketShopCommon.RegisterRawPage(npc, "@HMF", "当前最高魔法：", "<$HIGHMCINFO>", "<返回/@info>");
            MarketShopCommon.RegisterRawPage(npc, "@HGJ", "当前最高攻击：", "<$HIGHDCINFO>", "<返回/@info>");
            MarketShopCommon.RegisterRawPage(npc, "@HDJ", "当前最高等级：", "<$HIGHLEVELINFO>", "<返回/@info>");
        }

        private static void RegisterBaiRiMenGuest(NpcFileRegistry npc, bool includeClosedPlaceholders)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "通过你面前的阶梯就可以到达白日门",
                "不过你可要小心，那可是一条不归路",
                "<送我去[白日门]/@qubai>");
            RegisterTeleport(npc, "@qubai", "T1341", 33, 9);

            if (includeClosedPlaceholders)
            {
                RegisterClosedPage(npc, "@qubai◆", "白日门尚未开放");
            }
        }

        private static void RegisterSimplePassage(
            NpcFileRegistry npc,
            string prompt,
            string actionText,
            string label,
            string mapName,
            int x,
            int y)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "　",
                prompt,
                "<" + actionText + "/" + label + ">",
                "<离开/@Exit>");
            RegisterTeleport(npc, label, mapName, x, y);
        }

        private static void RegisterGameCommandPage(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@cha",
                "@离线摆摊 -- 庄园摆摊后离线挂机",
                "　　@元宝 -- 领取充值元宝",
                "　　@代练 -- 开启系统代练 领取代练经验",
                "　　　@喊 -- 全区喊话(5元宝/次)",
                "　　　@传 -- 千里传音(6元宝/次)",
                "　　@拒绝 -- 拒绝指定人物私聊",
                "　　@时间 -- 查看当前服务器时间",
                "　@洗红名 -- 使用声望降低PK值",
                "　　 @web -- 万能内嵌网页                       <返回/@main>");
        }

        private static void RegisterHuanJingPages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@huanjing",
                "　",
                "<幻境地图设置>：无双倍[经验+爆率]、BOSS随机刷新",
                "<幻境进入条件>：10万金币",
                "<10万金币进入[幻境]/@gohj2>",
                "<返 回/@main>");
            RegisterPaidTeleport(npc, "@gohj2", 100000, "h001", 74, 69, "幻境进入条件：10万金币");
        }

        private static void RegisterManorEnter(NpcFileRegistry npc, bool returnToBiQi)
        {
            npc.Page("@zhuangyuan", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckLevel(player, ">=", 11))
                {
                    context.Api.MessageBox(player, "等级达到11级才可以进入庄园");
                    return true;
                }

                context.Api.SetFlag(player, 168, returnToBiQi);
                context.Api.Teleport(player, "GA0", 69, 71);
                return true;
            });
        }

        private static void RegisterTrueLove(NpcFileRegistry npc, bool returnToBiQi)
        {
            npc.Page("@zhenai", (context, player, call, dialog) =>
            {
                if (!context.Api.CheckLevel(player, ">", 34) || !context.Api.CheckGold(player, ">=", 1000))
                {
                    context.Api.MessageBox(player, "真爱质询屋进入条件：35级+1000金币");
                    return true;
                }

                if (context.Api.TakeGold(player, 1000) != 1000)
                {
                    context.Api.MessageBox(player, "真爱质询屋进入条件：35级+1000金币");
                    return true;
                }

                context.Api.SetFlag(player, 168, returnToBiQi);
                context.Api.Teleport(player, "g002", 0, 0);
                return true;
            });
        }

        private static void RegisterMengZhongShopPortal(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@shangdian",
                "　",
                "<武器店/@wuqi>",
                "<衣服店/@yf>",
                "<首饰店/@ss>",
                "<书店/@shu>",
                "<仓库/@cangku>",
                "<返回/@main>");
            RegisterTeleport(npc, "@wuqi", "0159", 0, 0);
            RegisterTeleport(npc, "@yf", "0149", 0, 0);
            RegisterTeleport(npc, "@ss", "0158", 0, 0);
            RegisterTeleport(npc, "@shu", "0161", 0, 0);
            RegisterTeleport(npc, "@cangku", "0145", 0, 0);
        }

        private static void RegisterRewardPages(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@jiangli",
                "　",
                "<[冲级奖励]/@jiangli1>",
                "<[幸运奖励]/@jiangli2>",
                "<[攻沙奖励]/@jiangli3>",
                "<返回/@main>");
            MarketShopCommon.RegisterRawPage(npc, "@jiangli1",
                "　",
                "第一位等级达到[43级]的法师 奖励人民币100元 2-10名奖励QQ会员1个月",
                "第一位等级达到[42级]的战士 奖励人民币100元 2-10名奖励QQ会员1个月",
                "第一位等级达到[42级]的道士 奖励人民币100元 2-10名奖励QQ会员1个月",
                "以联系客服QQ的时间先后为准");
            MarketShopCommon.RegisterRawPage(npc, "@jiangli2",
                "　",
                "第一位打出[力量戒指]的玩家奖励人民币100元",
                "第一位打出[紫碧螺]的玩家奖励人民币100元",
                "第一位打出[泰坦戒指]的玩家奖励人民币100元 ",
                "以联系客服QQ的时间先后为准 装备不收回");
            MarketShopCommon.RegisterRawPage(npc, "@jiangli3",
                "　",
                "新区开区30-60天后，开始攻打沙巴克",
                "前三次攻沙由官方发起，全区统一递交头像",
                "占领沙城的行会分别奖励人民币：800元、1000元、1200元",
                "每次攻沙结束后，沙巴克由官方接管，确保公平",
                "注：前三次攻沙之间的时间间隔为7-10天，之后由各行会自主申请攻城！");
        }

        private static void RegisterClosedPage(NpcFileRegistry npc, string pageKey, string message)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.MessageBox(player, message);
                return true;
            });
        }

        private static void RegisterPaidTeleport(
            NpcFileRegistry npc,
            string pageKey,
            int gold,
            string mapName,
            int x,
            int y,
            string failMessage)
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

        private static void RegisterTeleport(NpcFileRegistry npc, string pageKey, string mapName, int x, int y)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                context.Api.Teleport(player, mapName, x, y);
                return true;
            });
        }

        private static void RegisterExitPages(ScriptRegistry registry, string root)
        {
            RegisterExitPage(registry.Npcs.For(root + "/比奇省传送员-0"));
            RegisterExitPage(registry.Npcs.For(root + "/盟重省传送员-3"));
            RegisterExitPage(registry.Npcs.For(root + "/封魔谷传送员-4"));
            RegisterExitPage(registry.Npcs.For(root + "/白日门传送员-11"));
            RegisterExitPage(registry.Npcs.For(root + "/苍月岛传送员-5"));
            RegisterExitPage(registry.Npcs.For(root + "/来客-D701"));
            RegisterExitPage(registry.Npcs.For(root + "/进白日门-1"));
            RegisterExitPage(registry.Npcs.For(root + "/出白日门-11"));
            RegisterExitPage(registry.Npcs.For(root + "/进封魔-1"));
            RegisterExitPage(registry.Npcs.For(root + "/出封魔-4"));
        }

        private static void RegisterExitPage(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@exit");
        }
    }
}
