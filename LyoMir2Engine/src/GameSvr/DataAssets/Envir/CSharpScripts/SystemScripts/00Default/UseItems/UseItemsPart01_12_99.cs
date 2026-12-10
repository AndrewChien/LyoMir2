using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    [ScriptModule("SystemScripts/00Default/UseItems/Part01_12_99", false)]
    public sealed class UseItemsPart01_12_99 : IScriptModule
    {
        private const string QFunctionNpc = "Market_Def/QFunction-0";
        private const string HeroReviveScrollName = "复活咒文书";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerUseItem(1, OnUseItem1);
            registry.RegisterOnPlayerUseItem(2, OnUseItem2);
            registry.RegisterOnPlayerUseItem(3, OnUseItem3);
            registry.RegisterOnPlayerUseItem(4, OnUseItem4);
            registry.RegisterOnPlayerUseItem(5, OnUseItem5);
            registry.RegisterOnPlayerUseItem(6, OnUseItem6);
            registry.RegisterOnPlayerUseItem(7, OnUseItem7);
            registry.RegisterOnPlayerUseItem(8, OnUseItem8);
            registry.RegisterOnPlayerUseItem(9, OnUseItem9);
            registry.RegisterOnPlayerUseItem(10, OnUseItem10);
            registry.RegisterOnPlayerUseItem(11, OnUseItem11);
            registry.RegisterOnPlayerUseItem(12, OnUseItem12);
            registry.RegisterOnPlayerUseItem(99, OnUseItem99);
        }

        private static ScriptHookResult OnUseItem1(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(1)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem2(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.ReducePKPoint(player, 100);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem3(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(3)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem4(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(4)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem5(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            var isMale = player.m_btGender == PlayGender.Man;
            context.Api.ToggleGender(player);
            context.Api.Hint(player, isMale ? "性别变为女性！请重新登录以生效" : "性别变为男性！请重新登录以生效");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem6(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.HasBuff(player, BuffType.物品掉落提升))
            {
                context.Api.GiveItem(player, "100%爆率卷", 1);
                context.Api.Hint(player, "不可重复使用该卷轴");
                return ScriptHookResult.Handled;
            }

            var stats = context.Api.LoadBuffStatsFromSetBuffs("落物纷飞");
            if (stats[Stat.物品掉落数率] == 0)
            {
                stats[Stat.物品掉落数率] = 100;
            }

            context.Api.AddBuff(player, BuffType.物品掉落提升, player, seconds: 86400, stats: stats, refreshStats: true);
            context.Api.Hint(player, "物品掉落爆率增加 100% ");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem7(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "经验值30%卷", 1);
            context.Api.GiveItem(player, "强化体能水30", 1);
            context.Api.GiveItem(player, "破坏圣水", 1);
            context.Api.GiveItem(player, "复活咒文书", 1);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem8(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "经验值30%卷", 1);
            context.Api.GiveItem(player, "强化体能水30", 1);
            context.Api.GiveItem(player, "魔法圣水", 1);
            context.Api.GiveItem(player, "复活咒文书", 1);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem9(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "经验值30%卷", 1);
            context.Api.GiveItem(player, "强化体能水30", 1);
            context.Api.GiveItem(player, "道术圣水", 1);
            context.Api.GiveItem(player, "复活咒文书", 1);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem10(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "护身符", 3000);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem11(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.ReducePKPoint(player, 10);
            context.Api.Hint(player, "PK值降低了10点");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem12(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            context.Api.GiveItem(player, "ElixirOfMight[1d]", 1);
            context.Api.GiveItem(player, "ElixirOfDefensive[1d]", 1);
            context.Api.GiveItem(player, "ElixirOf千年雪霜[1d]", 1);
            context.Api.GiveItem(player, "EXP20%[1d]", 1);
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem99(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.ReviveHero(player))
            {
                context.Api.Hint(player, "英雄已复活。");
                return ScriptHookResult.Handled;
            }

            var itemName = stdItem != null && !string.IsNullOrWhiteSpace(stdItem.Name)
                ? stdItem.Name
                : HeroReviveScrollName;
            context.Api.GiveItem(player, itemName, 1);
            context.Api.MessageBox(player, "未找到可复活的在线英雄或玩家型从属对象，" + itemName + "已返还。");
            return ScriptHookResult.Handled;
        }
    }
}
