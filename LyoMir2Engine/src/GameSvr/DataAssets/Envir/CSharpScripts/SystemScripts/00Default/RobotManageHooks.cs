using GameSvr.Scripting;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Robot_def/RobotManage.txt 的 @计时、@清零，以及 AutoRunRobot 的 C# 调度入口。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/RobotManageHooks")]
    public sealed class RobotManageHooks : IScriptModule
    {
        private static readonly string[] ClearLists =
        {
            "QuestDiary/圣诞名单.txt",
            "QuestDiary/藏宝阁名单.txt",
            "QuestDiary/黑铁手套名单.txt",
            "QuestDiary/命运之刃名单.txt",
            "QuestDiary/神秘洞口名单.txt"
        };

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnRobotTick(OnRobotTick);

            var npc = registry.Npcs.For("Robot_def/RobotManage");
            npc.Page("@main", (context, player, call, dialog) => true);
            npc.Page("@计时", (context, player, call, dialog) =>
            {
                TickMinute(context);
                return true;
            });
            npc.Page("@清零", (context, player, call, dialog) =>
            {
                ClearDailyLists(context);
                return true;
            });
            npc.Page("@Mir2m2假人系统脚本RM", (context, player, call, dialog) => true);
        }

        private static ScriptHookResult OnRobotTick(ScriptContext context, TPlayObject robot, string label, DateTime now)
        {
            if (string.Equals(label, "@计时", StringComparison.OrdinalIgnoreCase))
            {
                TickMinute(context);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(label, "@清零", StringComparison.OrdinalIgnoreCase))
            {
                ClearDailyLists(context);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(label, "@Mir2m2假人系统脚本RM", StringComparison.OrdinalIgnoreCase))
            {
                return ScriptHookResult.Handled;
            }

            return ScriptHookResult.Continue;
        }

        private static void TickMinute(ScriptContext context)
        {
            context.Api.IncrementGlobalInt("G3", 1);
        }

        private static void ClearDailyLists(ScriptContext context)
        {
            for (var i = 0; i < ClearLists.Length; i++)
            {
                context.Api.ClearNameList(ClearLists[i]);
            }
        }
    }
}
