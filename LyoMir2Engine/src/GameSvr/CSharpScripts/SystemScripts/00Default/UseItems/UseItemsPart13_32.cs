using GameSvr;
using GameSvr.Scripting;
using System;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    [ScriptModule("SystemScripts/00Default/UseItems/Part13_32", false)]
    public sealed class UseItemsPart13_32 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerUseItem(13, OnUseItem13);
            registry.RegisterOnPlayerUseItem(14, OnUseItem14);
            registry.RegisterOnPlayerUseItem(15, OnUseItem15);
            registry.RegisterOnPlayerUseItem(16, OnUseItem16);
            registry.RegisterOnPlayerUseItem(17, OnUseItem17);
            registry.RegisterOnPlayerUseItem(18, OnUseItem18);
            registry.RegisterOnPlayerUseItem(19, OnUseItem19);
            registry.RegisterOnPlayerUseItem(20, OnUseItem20);
            registry.RegisterOnPlayerUseItem(21, OnUseItem21);
            registry.RegisterOnPlayerUseItem(22, OnUseItem22);
            registry.RegisterOnPlayerUseItem(23, OnUseItem23);
            registry.RegisterOnPlayerUseItem(24, OnUseItem24);
            registry.RegisterOnPlayerUseItem(25, OnUseItem25);
            registry.RegisterOnPlayerUseItem(26, OnUseItem26);
            registry.RegisterOnPlayerUseItem(27, OnUseItem27);
            registry.RegisterOnPlayerUseItem(28, OnUseItem28);
            registry.RegisterOnPlayerUseItem(29, OnUseItem29);
            registry.RegisterOnPlayerUseItem(30, OnUseItem30);
            registry.RegisterOnPlayerUseItem(31, OnUseItem31);
            registry.RegisterOnPlayerUseItem(32, OnUseItem32);
        }

        private static bool Roll(int denominator)
        {
            if (denominator <= 0)
            {
                return false;
            }

            return M2Share.RandomNumber != null
                ? M2Share.RandomNumber.Random(denominator) == 0
                : new Random().Next(0, denominator) == 0;
        }

        private static ScriptHookResult OnUseItem13(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "太公钓竿[6M]", 1);
            context.Api.GiveItem(player, "高级摇轮", 1);
            context.Api.GiveItem(player, "高级鱼漂", 1);
            context.Api.GiveItem(player, "高级探鱼器", 1);
            context.Api.GiveItem(player, "鱼钩", 1);
            context.Api.GiveItem(player, "高级鱼饵", 3600);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem14(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "日闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "护身气幕", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "剑气爆", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "毒魔闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "邪爆闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "血龙闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "猫舌兰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "血风击", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "烈火身", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "血龙兽", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "先天气功", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "毒雾", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "天霜冰环", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "火龙气焰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "天上落焰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "很遗憾！什么都没得到。");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem15(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (Roll(450))
            {
                context.Api.GiveItem(player, "日闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(130))
            {
                context.Api.GiveItem(player, "护身气幕", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "金刚不坏", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "毒魔闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "邪爆闪", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(400))
            {
                context.Api.GiveItem(player, "血龙闪秘笈", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(150))
            {
                context.Api.GiveItem(player, "猫舌兰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(180))
            {
                context.Api.GiveItem(player, "血风击", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "烈火身", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "血龙兽", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(130))
            {
                context.Api.GiveItem(player, "先天气功", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "毒雾", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "天霜冰环", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(130))
            {
                context.Api.GiveItem(player, "火龙气焰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(300))
            {
                context.Api.GiveItem(player, "天上落焰", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "很遗憾！什么都没得到。");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem16(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (player.m_MyGuild != null)
            {
                context.Api.GiveGuildExp(player, 100);
                context.Api.Hint(player, "公会经验增加100点。");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "未加入公会，使用无效且物品消失！");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem17(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (player.m_MyGuild != null)
            {
                context.Api.GiveGuildExp(player, 250);
                context.Api.Hint(player, "公会经验增加250点。");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "未加入公会，使用物品无效且消失！");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem18(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (player.m_MyGuild != null)
            {
                context.Api.GiveGuildExp(player, 400);
                context.Api.Hint(player, "公会经验增加400点。");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "未加入公会，使用物品无效且消失！");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem19(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.GetBagFreeSlotCount(player) > 4)
            {
                context.Api.GiveItem(player, "勇泉水", 1);
                context.Api.GiveItem(player, "淡泉水", 1);
                context.Api.GiveItem(player, "寒泉水", 1);
                context.Api.GiveItem(player, "神泉水", 1);
                context.Api.GiveItem(player, "绽泉水", 1);
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "神泉水罐", 1);
            context.Api.Hint(player, "背包空间不足！！！");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem20(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "祝融石碎片", 700);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem21(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveExp(player, 999999);
            context.Api.Hint(player, "经验增加999999点。");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem22(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (Roll(580))
            {
                context.Api.GiveItem(player, "破凰天魔衣(男)1", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(580))
            {
                context.Api.GiveItem(player, "破凰天魔衣(女)1", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(男)1", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(女)1", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(男)2", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(女)2", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(男)3", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(女)3", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(男)4", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(女)4", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(男)5", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(520))
            {
                context.Api.GiveItem(player, "监视者铠甲(女)5", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(360))
            {
                context.Api.GiveItem(player, "灵晶甲胄(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(360))
            {
                context.Api.GiveItem(player, "灵晶甲胄(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "鹤羽圣衣(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "鹤羽圣衣(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(340))
            {
                context.Api.GiveItem(player, "青之魔甲(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(340))
            {
                context.Api.GiveItem(player, "青之魔甲(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(320))
            {
                context.Api.GiveItem(player, "绿之魔甲(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(320))
            {
                context.Api.GiveItem(player, "绿之魔甲(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(330))
            {
                context.Api.GiveItem(player, "赤之魔甲(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(330))
            {
                context.Api.GiveItem(player, "赤之魔甲(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(330))
            {
                context.Api.GiveItem(player, "黑虎甲胄(男)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(310))
            {
                context.Api.GiveItem(player, "黑虎甲胄(女)", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(310))
            {
                context.Api.GiveItem(player, "黑铁头盔", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(180))
            {
                context.Api.GiveItem(player, "英雄头盔", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(220))
            {
                context.Api.GiveItem(player, "通天冠", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "血龙头盔", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(260))
            {
                context.Api.GiveItem(player, "金萤帽", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "贤人帽", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(240))
            {
                context.Api.GiveItem(player, "青铜腰带", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(130))
            {
                context.Api.GiveItem(player, "钢铁腰带", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(240))
            {
                context.Api.GiveItem(player, "金刚腰带", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(230))
            {
                context.Api.GiveItem(player, "蛟龙腰带", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(380))
            {
                context.Api.GiveItem(player, "血龙腰带", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(120))
            {
                context.Api.GiveItem(player, "避魂靴", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(240))
            {
                context.Api.GiveItem(player, "赤鳞靴", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(330))
            {
                context.Api.GiveItem(player, "血龙长靴", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(340))
            {
                context.Api.GiveItem(player, "雾隐遁靴", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(280))
            {
                context.Api.GiveItem(player, "白虎避难靴", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "很遗憾！什么都没得到。");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem23(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (Roll(700))
            {
                context.Api.GiveItem(player, "金龙之链戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(650))
            {
                context.Api.GiveItem(player, "血龙戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(600))
            {
                context.Api.GiveItem(player, "暴压戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(550))
            {
                context.Api.GiveItem(player, "忠义戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(500))
            {
                context.Api.GiveItem(player, "蚩尤戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(450))
            {
                context.Api.GiveItem(player, "青血灵戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(400))
            {
                context.Api.GiveItem(player, "蓝龙戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(350))
            {
                context.Api.GiveItem(player, "叛逆戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(300))
            {
                context.Api.GiveItem(player, "夜魂戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(250))
            {
                context.Api.GiveItem(player, "魔心戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(200))
            {
                context.Api.GiveItem(player, "毁灭戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(150))
            {
                context.Api.GiveItem(player, "凤羽戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(150))
            {
                context.Api.GiveItem(player, "灵晶戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "飞龙戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            if (Roll(100))
            {
                context.Api.GiveItem(player, "紫金戒指", 1);
                context.Api.Hint(player, "恭喜");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "很遗憾！什么都没得到。");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem24(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.ReviveHero(player);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem25(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "D2056", 64, 347);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem26(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "D504", 210, 347);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem27(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "D023", 332, 38);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem28(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "D715", 269, 86);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem29(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "NAMMAN", 715, 122);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem30(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "hell201", 22, 50);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem31(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "hell301", 51, 30);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem32(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.Teleport(player, "GRAYCAVE_EAST", 260, 267);
            return ScriptHookResult.Handled;
        }
    }
}
