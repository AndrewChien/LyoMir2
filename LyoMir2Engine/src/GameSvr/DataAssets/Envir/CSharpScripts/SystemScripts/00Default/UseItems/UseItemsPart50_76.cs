using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    [ScriptModule("SystemScripts/00Default/UseItems/Part50_76", false)]
    public sealed class UseItemsPart50_76 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerUseItem(50, OnUseItem50);
            registry.RegisterOnPlayerUseItem(51, OnUseItem51);
            registry.RegisterOnPlayerUseItem(52, OnUseItem52);
            registry.RegisterOnPlayerUseItem(53, OnUseItem53);
            registry.RegisterOnPlayerUseItem(54, OnUseItem54);
            registry.RegisterOnPlayerUseItem(55, OnUseItem55);
            registry.RegisterOnPlayerUseItem(56, OnUseItem56);
            registry.RegisterOnPlayerUseItem(57, OnUseItem57);
            registry.RegisterOnPlayerUseItem(58, OnUseItem58);
            registry.RegisterOnPlayerUseItem(59, OnUseItem59);
            registry.RegisterOnPlayerUseItem(60, OnUseItem60);
            registry.RegisterOnPlayerUseItem(61, OnUseItem61);
            registry.RegisterOnPlayerUseItem(62, OnUseItem62);
            registry.RegisterOnPlayerUseItem(63, OnUseItem63);
            registry.RegisterOnPlayerUseItem(64, OnUseItem64);
            registry.RegisterOnPlayerUseItem(65, OnUseItem65);
            registry.RegisterOnPlayerUseItem(66, OnUseItem66);
            registry.RegisterOnPlayerUseItem(67, OnUseItem67);
            registry.RegisterOnPlayerUseItem(68, OnUseItem68);
            registry.RegisterOnPlayerUseItem(69, OnUseItem69);
            registry.RegisterOnPlayerUseItem(70, OnUseItem70);
            registry.RegisterOnPlayerUseItem(71, OnUseItem71);
            registry.RegisterOnPlayerUseItem(72, OnUseItem72);
            registry.RegisterOnPlayerUseItem(73, OnUseItem73);
            registry.RegisterOnPlayerUseItem(74, OnUseItem74);
            registry.RegisterOnPlayerUseItem(75, OnUseItem75);
            registry.RegisterOnPlayerUseItem(76, OnUseItem76);
        }

        private static ScriptHookResult GiveBundle6(ScriptContext context, TPlayObject player, string itemName, string bundleName)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.GetBagFreeSlotCount(player) > 1)
            {
                context.Api.GiveItem(player, itemName, 6);
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, bundleName, 1);
            context.Api.Hint(player, "背包空间不足！！！");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem50(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "体力恢复药", "打捆体力恢复药(小)");

        private static ScriptHookResult OnUseItem51(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "魔力恢复药", "打捆魔力恢复药(小)");

        private static ScriptHookResult OnUseItem52(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "体力恢复药(中)", "打捆体力恢复药(中)");

        private static ScriptHookResult OnUseItem53(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "魔力恢复药(中)", "打捆魔力恢复药(中)");

        private static ScriptHookResult OnUseItem54(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "体力恢复药(大)", "打捆体力恢复药(大)");

        private static ScriptHookResult OnUseItem55(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "魔力恢复药(大)", "打捆魔力恢复药(大)");

        private static ScriptHookResult OnUseItem56(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "体力恢复药(特)", "打捆体力恢复药(特)");

        private static ScriptHookResult OnUseItem57(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "魔力恢复药(特)", "打捆魔力恢复药(特)");

        private static ScriptHookResult OnUseItem58(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "回城卷", "打捆回城卷");

        private static ScriptHookResult OnUseItem59(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "随机传送卷", "打捆随机传送卷");

        private static ScriptHookResult OnUseItem60(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "行会回城卷", "打捆行会回城卷");

        private static ScriptHookResult OnUseItem61(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "地牢传送卷", "打捆地牢传送卷");

        private static ScriptHookResult OnUseItem62(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "筹码", "筹码包");

        private static ScriptHookResult OnUseItem63(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "黄色染料", "打捆黄色染料");

        private static ScriptHookResult OnUseItem64(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "红色染料", "打捆红色染料");

        private static ScriptHookResult OnUseItem65(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) =>
            GiveBundle6(context, player, "灰色染料", "打捆灰色染料");

        private static ScriptHookResult SetHair(ScriptContext context, TPlayObject player, byte hair)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.SetHair(player, hair);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem66(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 0);
        private static ScriptHookResult OnUseItem67(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 1);
        private static ScriptHookResult OnUseItem68(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 2);
        private static ScriptHookResult OnUseItem69(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 3);
        private static ScriptHookResult OnUseItem70(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 4);
        private static ScriptHookResult OnUseItem71(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 5);
        private static ScriptHookResult OnUseItem72(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 6);
        private static ScriptHookResult OnUseItem73(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 7);
        private static ScriptHookResult OnUseItem74(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem) => SetHair(context, player, 8);

        private static ScriptHookResult OnUseItem75(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.天灵水))
            {
                context.Api.GiveItem(player, "天灵水", 1);
                context.Api.Hint(player, "不能重复使用");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.天灵水, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem76(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.玉清水))
            {
                context.Api.GiveItem(player, "玉清水", 1);
                context.Api.Hint(player, "不能重复使用");
                return ScriptHookResult.Handled;
            }

            context.Api.AddBuffFromSetBuffs(player, BuffType.玉清水, player, seconds: 1800);
            return ScriptHookResult.Handled;
        }
    }
}
