using SystemModule;

namespace GameSvr
{
    internal static class GuildCreationScriptService
    {
        internal static bool TryRunCreateGuildFunctionLabel(TPlayObject chief)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (chief == null
                || functionNpc == null
                || chief.m_nScriptCreateGuildTriggerDepth > 0
                || !functionNpc.HasGotoLabel("@CreateGuild"))
            {
                return false;
            }

            try
            {
                chief.m_nScriptCreateGuildTriggerDepth++;
                functionNpc.GotoLable(chief, "@CreateGuild", false);
                return true;
            }
            finally
            {
                chief.m_nScriptCreateGuildTriggerDepth = Math.Max(0, chief.m_nScriptCreateGuildTriggerDepth - 1);
            }
        }
    }
}
