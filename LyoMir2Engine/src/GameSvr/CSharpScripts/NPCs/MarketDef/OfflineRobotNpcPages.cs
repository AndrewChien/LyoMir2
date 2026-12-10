using GameSvr.Scripting;
using LomScripts.SystemScripts._00Default;

namespace LomScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/OfflineRobotNpcPages")]
    public sealed class OfflineRobotNpcPages : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.Npcs.For("Market_Def/LEGM2.CC假人NPC/假人开始点我-jiaren")
                .Page("@main", StartOfflineRobot);
        }

        private static bool StartOfflineRobot(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            OfflineRobotSupport.StartOfflinePlay(context, player);
            context.Api.CloseNpcDialog(player, call);
            return true;
        }
    }
}
