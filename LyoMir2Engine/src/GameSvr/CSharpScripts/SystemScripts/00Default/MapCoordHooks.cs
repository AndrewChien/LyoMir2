using System;
using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/MapCoords.txt
    /// 以及其 #INCLUDE（Envir/SystemScripts/00Default/地图坐标触发/*.txt）。
    /// 返回 Cancel 时移动链会回滚当前位置，用于替代旧 txt 的坐标门禁。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/MapCoordHooks")]
    public sealed class MapCoordHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterActiveMapCoord("0", 347, 188);
            registry.RegisterActiveMapCoord("0", 347, 189);
            registry.RegisterActiveMapCoord("0", 346, 188);
            registry.RegisterActiveMapCoord("3", 861, 686);
            registry.RegisterActiveMapCoord("3", 862, 687);
            registry.RegisterActiveMapCoord("D10051", 178, 53);

            registry.RegisterOnPlayerMapCoord(OnPlayerMapCoord);
        }

        private static ScriptHookResult OnPlayerMapCoord(ScriptContext context, TPlayObject player, string mapFileName, int x, int y)
        {
            if (player == null)
            {
                return ScriptHookResult.Cancel;
            }

            if (IsMapCoord(mapFileName, "0", x, y, 347, 188)
                || IsMapCoord(mapFileName, "0", x, y, 347, 189)
                || IsMapCoord(mapFileName, "0", x, y, 346, 188))
            {
                if (context.Api.IsQuestCompleted(player, 154))
                {
                    return ScriptHookResult.Handled;
                }

                context.Api.Hint(player, "[Commander Luke] 站住！你不能进来和我说话。");
                return ScriptHookResult.Cancel;
            }

            if (IsMapCoord(mapFileName, "3", x, y, 861, 686)
                || IsMapCoord(mapFileName, "3", x, y, 862, 687))
            {
                if (player.m_nPkPoint > 199)
                {
                    return ScriptHookResult.Handled;
                }

                context.Api.Hint(player, "一股神秘的邪恶力量似乎在要把你推倒。");
                return ScriptHookResult.Cancel;
            }

            if (IsMapCoord(mapFileName, "D10051", x, y, 178, 53))
            {
                if (context.Api.IsQuestCompleted(player, 145))
                {
                    return ScriptHookResult.Handled;
                }

                context.Api.Hint(player, "一股神秘的邪恶力量似乎正在将你击退");
                return ScriptHookResult.Cancel;
            }

            return ScriptHookResult.Continue;
        }

        private static bool IsMapCoord(string currentMap, string expectedMap, int currentX, int currentY, int expectedX, int expectedY)
        {
            return string.Equals(currentMap, expectedMap, StringComparison.OrdinalIgnoreCase)
                && currentX == expectedX
                && currentY == expectedY;
        }
    }
}
