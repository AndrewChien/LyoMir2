using GameSvr.Scripting;
using LomScripts.SystemScripts._00Default;
using SystemModule;

namespace LomScripts.NPCs.MapQuestDef
{
    [ScriptModule("NPCs/MapQuestDef/QManagePages")]
    public sealed class QManagePages : IScriptModule
    {
        public const string NpcFileName = "MapQuest_def/QManage";
        private const string NpcFileNameCopy = "MapQuest_def/QManage - 副本";
        public const string RobotGlobalVars = OfflineRobotSupport.RobotGlobalVars;

        public void Register(ScriptRegistry registry)
        {
            RegisterPages(registry.Npcs.For(NpcFileName));
            RegisterPages(registry.Npcs.For(NpcFileNameCopy));
        }

        private static void RegisterPages(NpcFileRegistry npc)
        {
            npc.Page("@main", Main);
            npc.Page("@Resume", Resume);
            npc.Page("@Login", Login);
            npc.Page("@Member", Member);
            npc.Page("@踢人", Kick);
            npc.Page("@假人指定地图", MoveRobotToSpecifiedMap);
            npc.Page("@关闭指定地图", CloseSpecifiedMap);
            npc.Page("@关闭假人回家", CloseRobotHome);
            npc.Page("@关闭假人外出", CloseRobotOut);
            npc.Page("@假人延时下地图", MoveRobotToRandomMap);
            npc.Page("@主号道士", MainTaoistSupply);
            npc.Page("@英雄火龙", HeroFireDragonSupply);
            npc.Page("@假人英雄道士", HeroTaoistSupply);
            npc.Page("@改变踢出", ResetKickAllRobots);
        }

        private static bool Main(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            dialog.Say("QManage C# 系统页已接管登录、月卡和假人基础定时入口。");
            return true;
        }

        private static bool Login(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            // 真实登录入口由 LoginHooks 执行；这里承接手工跳转和 QManage 副本静态覆盖。
            return true;
        }

        private static bool Resume(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (context.Api.GetLevel(player) <= 0)
            {
                return true;
            }

            context.Api.LocalMessage(player, "╭──────────────────────────────╮", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "│╭────────────记忆传奇────────────╮│", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "││　　　　　　　　　　　　　　　　　　　　　　　　　　　　││", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "││　　　由于上次下线使用了离线功能　请小退后重新登陆　　　││", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "││　　　　　　　　　　　　　　　　　　　　　　　　　　　　││", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "│╰──────────-Jiyi.eeepk.Com-──────────╯│", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "╰──────────────────────────────╯", MsgColor.Red, MsgType.Hint);
            context.Api.Kick(player);
            return true;
        }

        private static bool Member(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (context.Api.IsAdmin(player))
            {
                context.Api.Teleport(player, "N109", 40, 40);
                context.Api.LocalMessage(player, "当前在线人数:" + (M2Share.UserEngine?.PlayObjectCount ?? 0) + "人.", MsgColor.Green, MsgType.Hint);
            }

            return true;
        }

        private static bool Kick(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.Kick(player);
            return true;
        }

        private static bool MoveRobotToSpecifiedMap(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            var mapName = context.Api.GetGlobalVar("新手地图", string.Empty);
            if (!string.IsNullOrWhiteSpace(mapName))
            {
                context.Api.SetDValue(player, 56, 1);
                context.Api.Teleport(player, mapName, 0, 0);
            }

            return true;
        }

        private static bool CloseSpecifiedMap(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            CloseSpecifiedMap(context, player);
            return true;
        }

        public static void CloseSpecifiedMap(ScriptContext context, TPlayObject player)
        {
            context.Api.SetGlobalInt("新手等级", 0);
            context.Api.SetGlobalVar("新手地图", string.Empty);
            context.Api.SaveGlobalInt(RobotGlobalVars, "新手等级", 0);
            context.Api.SaveGlobalValue(RobotGlobalVars, "新手地图", string.Empty);
            context.Api.SetDValue(player, 56, 0);
        }

        private static bool CloseRobotHome(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            CloseRobotHome(context);
            return true;
        }

        public static void CloseRobotHome(ScriptContext context)
        {
            context.Api.SetGlobalInt("假人回家", 0);
            context.Api.SaveGlobalInt(RobotGlobalVars, "假人回家", 0);
        }

        private static bool CloseRobotOut(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            CloseRobotOut(context);
            return true;
        }

        public static void CloseRobotOut(ScriptContext context)
        {
            context.Api.SetGlobalInt("假人外出", 0);
            context.Api.SaveGlobalInt(RobotGlobalVars, "假人外出", 0);
        }

        private static bool MoveRobotToRandomMap(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            MoveOfflineRobotRandomMap(context, player);
            return true;
        }

        public static void MoveOfflineRobotRandomMap(ScriptContext context, TPlayObject player)
        {
            OfflineRobotSupport.MoveRandomMap(context, player);
        }

        private static bool MainTaoistSupply(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            GiveMainTaoistAmulet(context, player);
            return true;
        }

        private static bool HeroFireDragonSupply(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (context.Api.HasAttachedHero(player))
            {
                if (!context.Api.HasHeroItem(player, "火龙之心", 1))
                {
                    context.Api.GiveHeroItem(player, "火龙之心", 1);
                }

                context.Api.TakeOnHeroItem(player, "火龙之心", Grobal2.U_BUJUK);
            }

            return true;
        }

        private static bool HeroTaoistSupply(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (context.Api.CheckHeroJob(player, "taoist") && !context.Api.HasHeroItem(player, "护身符", 1))
            {
                context.Api.GiveHeroItem(player, "护身符", 1);
            }

            return true;
        }

        public static void GiveMainTaoistAmulet(ScriptContext context, TPlayObject player)
        {
            if (player != null && context.Api.CheckJob(player, "taoist") && !context.Api.HasItem(player, "护身符", 1))
            {
                context.Api.GiveItem(player, "护身符", 1);
            }
        }

        private static bool ResetKickAllRobots(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            context.Api.SetGlobalInt("踢出所有假人", 0);
            context.Api.SaveGlobalInt(RobotGlobalVars, "踢出所有假人", 0);
            return true;
        }
    }
}
