using SystemModule;

namespace GameSvr
{
    internal static class GuildJoinScriptService
    {
        public static bool TryAddGuildMember(
            TPlayObject scriptPlayer,
            Association guild,
            TPlayObject joinPlayer,
            bool triggerBefore,
            bool notifyServerGroup)
        {
            if (scriptPlayer == null || guild == null || joinPlayer == null || string.IsNullOrWhiteSpace(joinPlayer.m_sCharName))
            {
                return false;
            }

            if (triggerBefore
                && !scriptPlayer.m_boJoinGuildScriptContext
                && TryCancelJoinGuild(scriptPlayer, joinPlayer.m_sCharName))
            {
                return false;
            }

            guild.AddMember(joinPlayer);
            if (notifyServerGroup)
            {
                M2Share.UserEngine?.SendServerGroupMsg(Grobal2.SS_207, M2Share.nServerIndex, guild.sGuildName);
            }

            joinPlayer.m_MyGuild = guild;
            joinPlayer.m_sGuildRankName = guild.GetRankName(joinPlayer, ref joinPlayer.m_nGuildRankNo);
            joinPlayer.RefShowName();
            TryRunJoinGuildFunctionLabel(joinPlayer);
            return true;
        }

        internal static bool TryRunJoinGuildFunctionLabel(TPlayObject joinPlayer)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (joinPlayer == null
                || functionNpc == null
                || joinPlayer.m_nScriptJoinGuildTriggerDepth > 0
                || !functionNpc.HasGotoLabel("@JoinGuild"))
            {
                return false;
            }

            try
            {
                joinPlayer.m_nScriptJoinGuildTriggerDepth++;
                functionNpc.GotoLable(joinPlayer, "@JoinGuild", false);
                return true;
            }
            finally
            {
                joinPlayer.m_nScriptJoinGuildTriggerDepth = Math.Max(0, joinPlayer.m_nScriptJoinGuildTriggerDepth - 1);
            }
        }

        private static bool TryCancelJoinGuild(TPlayObject scriptPlayer, string memberName)
        {
            if (scriptPlayer == null || M2Share.g_FunctionNPC == null)
            {
                return false;
            }

            var oldContext = scriptPlayer.m_boJoinGuildScriptContext;
            var oldStop = scriptPlayer.m_boScriptStopJoinGuild;
            var oldMemberName = scriptPlayer.m_sScriptJoinGuildMemberName;
            scriptPlayer.m_boJoinGuildScriptContext = true;
            scriptPlayer.m_boScriptStopJoinGuild = false;
            scriptPlayer.m_sScriptJoinGuildMemberName = memberName ?? string.Empty;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(scriptPlayer, "@BeforeJoinGuild", false);
                return scriptPlayer.m_boScriptStopJoinGuild;
            }
            finally
            {
                scriptPlayer.m_boJoinGuildScriptContext = oldContext;
                scriptPlayer.m_boScriptStopJoinGuild = oldStop;
                scriptPlayer.m_sScriptJoinGuildMemberName = oldMemberName;
            }
        }
    }
}
