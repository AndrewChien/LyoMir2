using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐本项目旧 KILLFUNC 击杀入口。
    /// 旧备份只存在 MapInfo.txt 的 KILLFUNC(1) 地图标记，未发现 @KillPlay1/@KillPlayMon1 业务页。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/KillHooks")]
    public sealed class KillHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerKillPlayer(OnPlayerKillPlayer);
            registry.RegisterOnPlayerKillMonster(OnPlayerKillMonster);
        }

        private static ScriptHookResult OnPlayerKillPlayer(ScriptContext context, TPlayObject killer, TPlayObject victim)
        {
            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnPlayerKillMonster(ScriptContext context, TPlayObject killer, TBaseObject monster)
        {
            return ScriptHookResult.Handled;
        }
    }
}
