using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.NPCs.MapQuestDef
{
    /// <summary>
    /// 自动生成：对齐 Envir/MapQuest_def/Q001-Q010.txt
    /// </summary>
    public sealed class MapQuestDefPages : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.Npcs.For("MapQuest_def/Q001").Page("@main", Q001);
            registry.Npcs.For("MapQuest_def/Q002").Page("@main", Q002);
            registry.Npcs.For("MapQuest_def/Q003").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(乾)"));
            registry.Npcs.For("MapQuest_def/Q004").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(巽)"));
            registry.Npcs.For("MapQuest_def/Q005").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(震)"));
            registry.Npcs.For("MapQuest_def/Q006").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(兑)"));
            registry.Npcs.For("MapQuest_def/Q007").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(离)"));
            registry.Npcs.For("MapQuest_def/Q008").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(坤)"));
            registry.Npcs.For("MapQuest_def/Q009").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(艮)"));
            registry.Npcs.For("MapQuest_def/Q010").Page("@main", (context, player, call, dialog) => RequireGem(context, player, "八卦宝石(坎)"));
        }

        private static bool Q001(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.LocalMessage(player, "提示：为防止挂机挖矿，仅限本地图出矿！", MsgColor.Green, MsgType.Say);
            return true;
        }

        private static bool Q002(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.GiveItem(player, "精灵头盔", 1);
            context.Api.Teleport(player, "1", 237, 308);
            return true;
        }

        private static bool RequireGem(ScriptContext context, TPlayObject player, string itemName)
        {
            if (context.Api.HasItem(player, itemName, 1))
            {
                context.Api.TakeItem(player, itemName, 1);
                context.Api.LocalMessage(player, "提示：成功进入!!!", MsgColor.Blue, MsgType.Say);
                return true;
            }

            context.Api.LocalMessage(player, "提示：你闯入了任务地图,连接中断!!!", MsgColor.Red, MsgType.Say);
            context.Api.Kick(player);
            return true;
        }
    }
}
