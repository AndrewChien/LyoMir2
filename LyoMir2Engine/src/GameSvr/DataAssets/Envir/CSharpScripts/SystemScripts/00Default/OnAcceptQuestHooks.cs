using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/OnAcceptQuests.txt
    /// 以及其 #INSERT（Envir/SystemScripts/00Default/接受任务触发/149AQ.txt）。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/OnAcceptQuestHooks")]
    public sealed class OnAcceptQuestHooks : IScriptModule
    {
        private const int Quest149 = 149;
        private const string Quest149Map = "D10071";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerAcceptQuest(OnPlayerAcceptQuest);
        }

        private static ScriptHookResult OnPlayerAcceptQuest(ScriptContext context, TPlayObject player, int questIndex)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (questIndex != Quest149)
            {
                return ScriptHookResult.Continue;
            }

            if (context.Api.GetPlayerCountOnMap(Quest149Map) > 0)
            {
                context.Api.Hint(player, "在这之前已经有人在尝试了！");
                return ScriptHookResult.Handled;
            }

            context.Api.ClearMonsters(Quest149Map, instanceId: 1);
            context.Api.MonGen(Quest149Map, x: 17, y: 21, monsterName: "赤月恶魔1", count: 1);
            context.Api.Teleport(player, Quest149Map, x: 0, y: 0);
            context.Api.Hint(player, "去杀了它！");

            return ScriptHookResult.Handled;
        }
    }
}
