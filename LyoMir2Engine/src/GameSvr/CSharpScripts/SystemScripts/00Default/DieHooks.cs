using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/Die.txt
    /// 以及其 #INSERT（Envir/SystemScripts/00Default/死亡触发/小于25级.txt）。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/DieHooks")]
    public sealed class DieHooks : IScriptModule
    {
        private const string OfflineRobotNameList = "QuestDiary/LEGM2.CC假人系统/假人名单列表.txt";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerDie(OnPlayerDie);
            registry.RegisterOnPlayerRevive(OnPlayerRevive);
        }

        private static ScriptHookResult OnPlayerDie(ScriptContext context, TPlayObject player, TBaseObject lastHitter)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (player.Level < 25)
            {
                context.Api.Hint(player, "你死亡了");
            }

            HandleQFunctionPlayDie(context, player, lastHitter);

            return ScriptHookResult.Handled;
        }

        private static ScriptHookResult OnPlayerRevive(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (context.Api.NameListContains(OfflineRobotNameList, player.m_sCharName))
            {
                HandleOfflineRobotRevive(context, player);
            }

            return ScriptHookResult.Handled;
        }

        private static void HandleQFunctionPlayDie(ScriptContext context, TPlayObject player, TBaseObject lastHitter)
        {
            var mapName = player.m_PEnvir?.sMapDesc ?? context.Api.GetCurrentMap(player);
            if (lastHitter != null && lastHitter.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                var killerName = lastHitter.m_sCharName;
                var message = $"[{killerName}]在{mapName}把[{player.m_sCharName}]杀害了.兄弟们帮忙打个120看能否抢救";
                context.Api.ScriptSendMessage(message, channel: 1, frontColor: 58, backColor: 0);
                context.Api.ScriptSendMessage(message, channel: 1, frontColor: 58, backColor: 0);
            }
            else
            {
                var killerName = lastHitter?.m_sCharName ?? "未知";
                var message = $"凶残的[{killerName}]在{mapName}把[{player.m_sCharName}]给分尸了";
                context.Api.ScriptSendMessage(message, channel: 1, frontColor: 58, backColor: 0);
                context.Api.ScriptSendMessage(message, channel: 1, frontColor: 58, backColor: 0);
            }

            context.Api.DelayDefaultNpcPageMilliseconds(player, 6000, "@假人上线A");
        }

        internal static bool HandleOfflineRobotRevive(ScriptContext context, TPlayObject player)
        {
            if (player == null || !context.Api.NameListContains(OfflineRobotNameList, player.m_sCharName))
            {
                return true;
            }

            context.Api.ScriptSendMessage($"★玛法勇士〖{player.m_sCharName}〗来到了{M2Share.g_Config.sServerName}.顿时电闪雷鸣.风云再起", channel: 0);
            context.Api.RevivePlayerFull(player);
            context.Api.Teleport(player, "3", 330, 330);
            context.Api.SetTimer(player, 9, 1);
            context.Api.DelayDefaultNpcPageMilliseconds(player, 4000, "@复活继续");
            return true;
        }

        internal static bool HandleOfflineRobotRandomMap(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return true;
            }

            if (M2Share.RandomNumber == null || M2Share.RandomNumber.Random(2) == 0)
            {
                MoveOfflineRobot(context, player, "65", "龙源血路");
                return true;
            }

            if (M2Share.RandomNumber == null || M2Share.RandomNumber.Random(1) == 0)
            {
                MoveOfflineRobot(context, player, "H007", "环境七层");
                return true;
            }

            MoveOfflineRobot(context, player, "Fama1", "玛雅神殿");
            return true;
        }

        private static void MoveOfflineRobot(ScriptContext context, TPlayObject player, string mapName, string displayName)
        {
            context.Api.RandomTeleport(player, mapName);
            context.Api.SetAttackMode(player, M2Share.HAM_GUILD);
            context.Api.ScriptSendMessage($"玩家[{player.m_sCharName}],进入{displayName},神殿皇宫拥有超大BOSS,建议组队前往!", channel: 0);
        }
    }
}
