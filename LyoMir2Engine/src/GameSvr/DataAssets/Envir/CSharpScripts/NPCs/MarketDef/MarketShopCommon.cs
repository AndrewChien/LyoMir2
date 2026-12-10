using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    internal static class MarketShopCommon
    {
        public static void RegisterShop(ScriptRegistry registry, string npcFileName, NpcShopDefinition definition)
        {
            registry.RegisterNpcShop(definition);
            registry.Npcs.For(npcFileName).Page("@exit", (context, player, call, dialog) => true);
        }

        public static void RegisterRawPage(NpcFileRegistry npc, string pageKey, params string[] lines)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                dialog.Say(lines);
                return true;
            });
        }

        public static void RegisterEmptyCommandPage(NpcFileRegistry npc, string pageKey)
        {
            npc.Page(pageKey, (context, player, call, dialog) => true);
        }

        public static void RegisterArmorPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情需要我帮忙吗？",
                "<买/@buy>衣服",
                "<卖/@sell>衣服",
                "<修复/@repair>衣服",
                "<特殊修理/@s_repair>",
                "<关闭/@exit>");
            RegisterRawPage(npc, "@buy", "要购买什么吗？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "请放上去要卖的衣服，我给估价。", "头盔和帽子也收购，", "最好在这儿一起卖吧。", "<返 回/@Main>");
            RegisterRawPage(npc, "@repair", "可以修复衣服，头盔，帽子。", "<返 回/@Main>");
            RegisterRawPage(npc, "~@repair", "修得还算不错。", "<返 回/@Main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        public static void RegisterWeaponPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@main",
                "欢迎光临。请问有什么事情帮忙吗？",
                "<买/@buy>武器",
                "<卖/@sell>武器",
                "<修理/@repair>武器",
                "<特殊修理/@s_repair>",
                "<关 闭/@exit>");
            RegisterRawPage(npc, "@buy", "请挑选要购买的物品。", "<返 回/@main>");
            RegisterRawPage(npc, "@sell", "请放上去要卖的武器。", "<返 回/@main>");
            RegisterRawPage(npc, "@repair", "要修理武器吗？", "<返 回/@main>");
            RegisterRawPage(npc, "~@repair", "已经修好了。", "<返 回/@main>");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        public static void RegisterGroceryPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@main",
                "欢迎光临，有什么事情吗？",
                "<买/@buy>东西",
                "<卖/@sell>东西",
                "<关 闭/@exit>");
            RegisterRawPage(npc, "@buy", "需要购买什么东西？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "这里还有蜡烛，随机传送卷，地牢逃脱卷等等.", "<返 回/@Main>");
        }

        public static void RegisterPotionPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@main",
                "欢迎，在这里你可以买一些常见的药品。",
                "<买/@buy> 药品",
                "<卖/@sell> 药品",
                "<离 开/@exit>");
            RegisterRawPage(npc, "@buy", "你想买点什么药品？", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "给我看看你的东西。", "<返 回/@Main>");
        }

        public static void RegisterBookPages(NpcFileRegistry npc)
        {
            RegisterRawPage(npc, "@main",
                "欢迎，你想买些修炼的书吗？",
                "<买/@buy>  书",
                "<卖/@sell>  书",
                "<[询问高级技能书的出处]/@helpbooks>",
                "<离 开/@exit>");
            RegisterRawPage(npc, "@buy", "请选择你想要买的书。", "<返 回/@Main>");
            RegisterRawPage(npc, "@sell", "给我看看你的书。", "<返 回/@Main>");
            RegisterRawPage(npc, "@helpbooks",
                "　",
                "我这里只卖初级技能书，其他技能书可以在各种<僵尸>身上获得，",
                "象《半月弯刀》《野蛮冲撞》《烈火剑法》《地狱雷光》《魔法盾》",
                "《圣言术》《冰咆哮》《困魔咒》《群体治疗术》《召唤神兽》这些",
                "高级技能书只能在<尸王>身上获得！",
                "<返回/@main>");
            RegisterEmptyCommandPage(npc, "@repair");
            RegisterEmptyCommandPage(npc, "@s_repair");
        }

        public static NpcShopGoodDefinition[] BookGoods()
        {
            return new[]
            {
                Good("基本剑术", 100, 10),
                Good("火球术", 100, 10),
                Good("治愈术", 100, 10),
                Good("精神力战法", 100, 10),
                Good("抗拒火环", 100, 10),
                Good("诱惑之光", 100, 10),
                Good("地狱火", 100, 10),
                Good("施毒术", 100, 10),
                Good("攻杀剑术", 100, 10),
                Good("雷电术", 100, 10),
                Good("瞬息移动", 100, 10),
                Good("大火球", 100, 10),
                Good("爆裂火焰", 100, 10),
                Good("灵魂火符", 100, 10),
                Good("召唤骷髅", 100, 10),
                Good("隐身术", 100, 10),
                Good("集体隐身术", 100, 10)
            };
        }

        public static NpcShopGoodDefinition[] ArmorGoods()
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

        public static NpcShopGoodDefinition[] WeaponGoods()
        {
            return new[]
            {
                Good("木剑", 10, 10),
                Good("匕首", 10, 10),
                Good("青铜剑", 10, 10),
                Good("鹤嘴锄", 20, 10),
                Good("短剑", 10, 10),
                Good("铁剑", 10, 10),
                Good("青铜斧", 10, 10)
            };
        }

        public static NpcShopGoodDefinition[] FullPotionGoods()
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

        public static NpcShopGoodDefinition[] GroceryGoods()
        {
            return new[]
            {
                Good("蜡烛", 20, 3),
                Good("随机传送卷", 100, 3),
                Good("地牢逃脱卷", 100, 3),
                Good("随机传送卷包", 100, 3),
                Good("地牢逃脱卷包", 100, 3),
                Good("护身符", 100, 3),
                Good("黄色药粉", 100, 3),
                Good("灰色药粉", 100, 3)
            };
        }

        public static NpcShopGoodDefinition[] RingGoods()
        {
            return new[]
            {
                Good("古铜戒指", 10, 10),
                Good("六角戒指", 10, 10),
                Good("玻璃戒指", 10, 10),
                Good("牛角戒指", 10, 10)
            };
        }

        public static NpcShopGoodDefinition[] BraceletGoods()
        {
            return new[]
            {
                Good("小手镯", 10, 3),
                Good("银手镯", 10, 3),
                Good("铁手镯", 10, 3),
                Good("钢手镯", 10, 3)
            };
        }

        public static NpcShopGoodDefinition[] AccessoryGoods()
        {
            return new[]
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
            };
        }

        public static NpcShopGoodDefinition[] NecklaceGoods()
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

        public static NpcShopGoodDefinition Good(string itemName, ushort count, int refillTimeMinutes)
        {
            return new NpcShopGoodDefinition(itemName, count, refillTimeMinutes);
        }
    }
}
