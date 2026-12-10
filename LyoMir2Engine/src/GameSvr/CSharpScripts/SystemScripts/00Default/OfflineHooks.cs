using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Market_Def/QFunction-0.txt 的 @OnLogout_OffLinePlaying。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/OfflineHooks")]
    public sealed class OfflineHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerOffline(OnPlayerOffline);
        }

        private static ScriptHookResult OnPlayerOffline(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (player.InSafeZone())
            {
                context.Api.SetAutoGetExp(player, seconds: 1400, point: 1, safeZoneOnly: true);
                context.Api.DelayDefaultNpcPageMilliseconds(player, 15000, "@假人技能");
            }

            if (player.Level >= 35)
            {
                context.Api.SetAdminMode(player, true);
                context.Api.EnableOfflineAutoExp(player, seconds: 7200, point: 1);
                return ScriptHookResult.Handled;
            }

            context.Api.Kick(player);
            return ScriptHookResult.Handled;
        }
    }
}
