using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default.UseItems
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/HeroUseItems.txt（shape=500/530/536/542）。
    /// 说明：
    /// - 500 优先给当前已挂接的玩家型英雄添加经验加成，无英雄时回落玩家自身。
    /// - 530/536/542 为显式未开放页，本项目旧 txt 未提供 PremiumPass 业务实现。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/UseItems/Part500_542", false)]
    public sealed class UseItemsPart500_542 : IScriptModule
    {
        private const int PremiumPassSeconds = 86400;
        private const int DoubleExpBonusRate = 100;
        private const string QFunctionNpc = "Market_Def/QFunction-0";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerUseItem(500, OnUseItem500);
            registry.RegisterOnPlayerUseItem(530, OnUseItem530);
            registry.RegisterOnPlayerUseItem(536, OnUseItem536);
            registry.RegisterOnPlayerUseItem(542, OnUseItem542);
        }

        private static ScriptHookResult OnUseItem500(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            var hero = context.Api.GetAttachedHero(player);
            var target = hero ?? player;

            context.Api.AddBuff(
                target: target,
                type: BuffType.获取经验提升,
                owner: player,
                seconds: PremiumPassSeconds,
                stats: new Stats { [Stat.经验增长数率] = DoubleExpBonusRate },
                refreshStats: true);

            context.Api.Hint(player, hero == null ? "双倍经验 持续一天" : "英雄双倍经验 持续一天");
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem530(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(530)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem536(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(536)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnUseItem542(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            return player == null
                ? ScriptHookResult.Handled
                : context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "[@_UseItem(542)]") ? ScriptHookResult.Handled : ScriptHookResult.Handled;
        }
    }
}
