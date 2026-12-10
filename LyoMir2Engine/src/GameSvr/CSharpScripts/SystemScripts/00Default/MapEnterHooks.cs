using GameSvr.Scripting;
using System;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/MapEnter.txt
    /// 以及其 #INSERT（Envir/SystemScripts/00Default/地图触发/*.txt）。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/MapEnterHooks")]
    public sealed class MapEnterHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerMapEnter(OnPlayerMapEnter);
        }

        private static ScriptHookResult OnPlayerMapEnter(ScriptContext context, TPlayObject player, string mapFileName)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (string.Equals(mapFileName, "0", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.LocalMessage(player, "你进入了比奇省", ChatType.Announcement);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(mapFileName, "InDun4_EVENT1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mapFileName, "InDun4_EVENT2", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.AddBuffFromSetBuffs(player, BuffType.暗影侵袭, player, seconds: 60);
                context.Api.Hint(player, "陵寝中的暗影之力开始侵袭你的肌肤");
                return ScriptHookResult.Handled;
            }

            return ScriptHookResult.Handled;
        }
    }
}
