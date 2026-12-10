using SystemModule;

namespace GameSvr
{
    internal static class GuildExitScriptService
    {
        public static bool TryRemoveGuildMember(
            TPlayObject scriptPlayer,
            Association guild,
            string memberName,
            bool guildMasterRemove,
            bool triggerBefore,
            bool triggerAfter,
            bool notifyServerGroup,
            out TPlayObject removedPlayer)
        {
            removedPlayer = null;
            memberName = (memberName ?? string.Empty).Trim();
            if (scriptPlayer == null || guild == null || string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            if (triggerBefore
                && !scriptPlayer.m_boExitGuildScriptContext
                && TryCancelExitGuild(scriptPlayer, memberName, guildMasterRemove))
            {
                return false;
            }

            if (!guild.DelMember(memberName))
            {
                return false;
            }

            removedPlayer = M2Share.UserEngine?.GetPlayObject(memberName);
            if (removedPlayer != null)
            {
                ClearOnlineGuildState(removedPlayer);
            }

            if (notifyServerGroup)
            {
                M2Share.UserEngine?.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, guild.sGuildName);
            }

            if (triggerAfter && removedPlayer != null)
            {
                TriggerExitGuild(removedPlayer);
            }

            return true;
        }

        private static bool TryCancelExitGuild(TPlayObject scriptPlayer, string memberName, bool guildMasterRemove)
        {
            if (scriptPlayer == null || M2Share.g_FunctionNPC == null)
            {
                return false;
            }

            var oldContext = scriptPlayer.m_boExitGuildScriptContext;
            var oldStop = scriptPlayer.m_boScriptStopExitGuild;
            var oldMemberName = scriptPlayer.m_sScriptExitGuildMemberName;
            scriptPlayer.m_boExitGuildScriptContext = true;
            scriptPlayer.m_boScriptStopExitGuild = false;
            scriptPlayer.m_sScriptExitGuildMemberName = memberName;
            try
            {
                if (guildMasterRemove)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptPlayer, "@DelGuildMemBefore", false);
                }

                if (!scriptPlayer.m_boScriptStopExitGuild)
                {
                    M2Share.g_FunctionNPC.GotoLable(scriptPlayer, "@ExitGuildBefore", false);
                }

                return scriptPlayer.m_boScriptStopExitGuild;
            }
            finally
            {
                scriptPlayer.m_boExitGuildScriptContext = oldContext;
                scriptPlayer.m_boScriptStopExitGuild = oldStop;
                scriptPlayer.m_sScriptExitGuildMemberName = oldMemberName;
            }
        }

        private static void TriggerExitGuild(TPlayObject removedPlayer)
        {
            M2Share.g_FunctionNPC?.GotoLable(removedPlayer, "@ExitGuild", false);
        }

        private static void ClearOnlineGuildState(TPlayObject player)
        {
            player.m_MyGuild = null;
            player.RefRankInfo(0, string.Empty);
            player.RefShowName();
        }
    }
}
