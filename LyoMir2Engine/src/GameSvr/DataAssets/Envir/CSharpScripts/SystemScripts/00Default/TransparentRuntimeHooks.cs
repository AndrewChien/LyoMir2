using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 当前旧脚本备份未发现对应业务页的运行时 Hook。
    /// 透明注册为 Continue，保持原有战斗、掉落、拾取、施法和传送默认逻辑不变。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/TransparentRuntimeHooks")]
    public sealed class TransparentRuntimeHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerMapTeleportBefore(OnPlayerMapTeleportBefore);
            registry.RegisterOnPlayerMapTeleportAfter(OnPlayerMapTeleportAfter);
            registry.RegisterOnPlayerRegionEnter(OnPlayerRegionEnter);
            registry.RegisterOnPlayerRegionLeave(OnPlayerRegionLeave);
            registry.RegisterOnPlayerDamageBefore(OnPlayerDamageBefore);
            registry.RegisterOnPlayerDamageAfter(OnPlayerDamageAfter);
            registry.RegisterOnPlayerMagicCastBefore(OnPlayerMagicCastBefore);
            registry.RegisterOnPlayerMagicCastAfter(OnPlayerMagicCastAfter);
            registry.RegisterOnPlayerItemPickupCheck(OnPlayerItemPickupCheck);
            registry.RegisterOnPlayerItemUseCheck(OnPlayerItemUseCheck);
            registry.RegisterOnMonsterSpawn(OnMonsterSpawn);
            registry.RegisterOnMonsterDie(OnMonsterDie);
            registry.RegisterOnMonsterDrop(OnMonsterDrop);
            registry.RegisterOnMonsterAiTarget(OnMonsterAiTarget);
            registry.RegisterOnMonsterAiSkill(OnMonsterAiSkill);
            registry.RegisterOnMonsterAiMove(OnMonsterAiMove);
            registry.RegisterOnActivityProgressBefore(OnActivityProgressBefore);
            registry.RegisterOnActivityProgressAfter(OnActivityProgressAfter);
            registry.RegisterOnActivityResultBefore(OnActivityResultBefore);
            registry.RegisterOnActivityResultAfter(OnActivityResultAfter);
            registry.RegisterOnActivityRewardBefore(OnActivityRewardBefore);
            registry.RegisterOnActivityRewardAfter(OnActivityRewardAfter);
            registry.RegisterOnShopPriceBefore(OnShopPriceBefore);
            registry.RegisterOnShopPriceAfter(OnShopPriceAfter);
            registry.RegisterOnMarketFeeBefore(OnMarketFeeBefore);
            registry.RegisterOnMarketFeeAfter(OnMarketFeeAfter);
            registry.RegisterOnMailCostBefore(OnMailCostBefore);
            registry.RegisterOnMailCostAfter(OnMailCostAfter);
        }

        private static ScriptHookResult OnPlayerMapTeleportBefore(ScriptContext context, TPlayObject player, PlayerMapTeleportRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerMapTeleportAfter(ScriptContext context, TPlayObject player, PlayerMapTeleportResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerRegionEnter(ScriptContext context, TPlayObject player, PlayerRegionEvent e) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerRegionLeave(ScriptContext context, TPlayObject player, PlayerRegionEvent e) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerDamageBefore(ScriptContext context, TPlayObject player, PlayerDamageRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerDamageAfter(ScriptContext context, TPlayObject player, PlayerDamageResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerMagicCastBefore(ScriptContext context, TPlayObject player, PlayerMagicCastRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerMagicCastAfter(ScriptContext context, TPlayObject player, PlayerMagicCastResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerItemPickupCheck(ScriptContext context, TPlayObject player, PlayerItemPickupCheckRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnPlayerItemUseCheck(ScriptContext context, TPlayObject player, PlayerItemUseCheckRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterSpawn(ScriptContext context, TBaseObject monster, MonGenInfo monGen) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterDie(ScriptContext context, TBaseObject monster, TBaseObject lastHitter) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterDrop(ScriptContext context, TBaseObject monster, TBaseObject dropOwner) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterAiTarget(ScriptContext context, TBaseObject monster, MonsterAiTargetSelectRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterAiSkill(ScriptContext context, TBaseObject monster, MonsterAiSkillSelectRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMonsterAiMove(ScriptContext context, TBaseObject monster, MonsterAiMoveRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityProgressBefore(ScriptContext context, ActivityProgressRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityProgressAfter(ScriptContext context, ActivityProgressResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityResultBefore(ScriptContext context, ActivityResultRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityResultAfter(ScriptContext context, ActivityResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityRewardBefore(ScriptContext context, ActivityRewardRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnActivityRewardAfter(ScriptContext context, ActivityRewardResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnShopPriceBefore(ScriptContext context, ShopPriceRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnShopPriceAfter(ScriptContext context, ShopPriceResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMarketFeeBefore(ScriptContext context, MarketFeeRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMarketFeeAfter(ScriptContext context, MarketFeeResult result) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMailCostBefore(ScriptContext context, MailCostRequest request) => ScriptHookResult.Continue;

        private static ScriptHookResult OnMailCostAfter(ScriptContext context, MailCostResult result) => ScriptHookResult.Continue;
    }
}
