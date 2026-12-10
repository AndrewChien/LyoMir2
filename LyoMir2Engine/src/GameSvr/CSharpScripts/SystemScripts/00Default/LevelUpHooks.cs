using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/LevelUp.txt
    /// 以及其 #INCLUDE 链（Envir/SystemScripts/00Default/等级触发/*.txt）。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/LevelUpHooks")]
    public sealed class LevelUpHooks : IScriptModule
    {
        private const int NewbieGuildKickLevel = 25;
        private const string NewbieGuildNameList = "../NameLists/新人公会列表.txt";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerLevelUp(OnPlayerLevelUp);
        }

        private static ScriptHookResult OnPlayerLevelUp(ScriptContext context, TPlayObject player, int previousLevel, int currentLevel)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            HandleNewbieGuild(context, player);
            HandleLevel15Trigger(context, player);
            HandleAncientWoomaTemple(context, player);
            HandleAncientStoneTemple(context, player);
            HandleAncientZumaTemple(context, player);
            HandleAncientPrajnaStoneCave(context, player);
            HandleQFunctionLevelUp(context, player, currentLevel);

            return ScriptHookResult.Handled;
        }

        private static void HandleNewbieGuild(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= NewbieGuildKickLevel)
            {
                return;
            }

            if (!context.Api.NameListContains(NewbieGuildNameList, player.Name))
            {
                return;
            }

            if (!context.Api.TryRemoveFromGuild(player))
            {
                return;
            }

            context.Api.RemoveNameFromNameList(NewbieGuildNameList, player.Name);
        }

        private static void HandleLevel15Trigger(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= 15 || player.Level >= 21)
            {
                return;
            }

            context.Api.Teleport(player, "D002", x: 0, y: 0);
        }

        private static void HandleAncientWoomaTemple(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= 47 || player.Level >= 49)
            {
                return;
            }

            if (context.Api.IsOnMap(player, "D022A") ||
                context.Api.IsOnMap(player, "D023A") ||
                context.Api.IsOnMap(player, "D024A"))
            {
                context.Api.Teleport(player, "D022", x: 0, y: 0);
            }
        }

        private static void HandleAncientStoneTemple(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= 42 || player.Level >= 44)
            {
                return;
            }

            if (context.Api.IsOnMap(player, "D710A") ||
                context.Api.IsOnMap(player, "D711A") ||
                context.Api.IsOnMap(player, "D712A") ||
                context.Api.IsOnMap(player, "D713A"))
            {
                context.Api.Teleport(player, "D712", x: 0, y: 0);
            }
        }

        private static void HandleAncientZumaTemple(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= 69 || player.Level >= 71)
            {
                return;
            }

            if (context.Api.IsOnMap(player, "0157A") ||
                context.Api.IsOnMap(player, "D501A") ||
                context.Api.IsOnMap(player, "D502A") ||
                context.Api.IsOnMap(player, "D503A"))
            {
                context.Api.Teleport(player, "D502", x: 0, y: 0);
            }
        }

        private static void HandleAncientPrajnaStoneCave(ScriptContext context, TPlayObject player)
        {
            if (player.Level <= 55 || player.Level >= 57)
            {
                return;
            }

            if (context.Api.IsOnMap(player, "D2051A") ||
                context.Api.IsOnMap(player, "D2054A") ||
                context.Api.IsOnMap(player, "D2055A"))
            {
                context.Api.Teleport(player, "D2072", x: 0, y: 0);
            }
        }

        private static void HandleQFunctionLevelUp(ScriptContext context, TPlayObject player, int currentLevel)
        {
            if (currentLevel == 11)
            {
                context.Api.ClearDisableSendMsg(player);
                context.Api.MessageBox(player, "恭喜达到11级，禁言解除！");
                return;
            }

            if (currentLevel != 35)
            {
                return;
            }

            context.Api.LocalMessage(player, "╭────────────────────────────╮", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "│恭喜达到35级，请到【杂货铺】购买月卡，否则将不能正常游戏│", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "│恭喜达到35级，请到【杂货铺】购买月卡，否则将不能正常游戏│", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "│恭喜达到35级，请到【杂货铺】购买月卡，否则将不能正常游戏│", MsgColor.Red, MsgType.Hint);
            context.Api.LocalMessage(player, "╰────────────────────────────╯", MsgColor.Red, MsgType.Hint);
            context.Api.MessageBox(player, "恭喜达到35级，请到【杂货铺】购买月卡，否则将不能正常游戏！");
        }
    }
}
