using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/Daily.txt（当前为空）。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/DailyHooks")]
    public sealed class DailyHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerDaily(OnPlayerDaily);
        }

        private static ScriptHookResult OnPlayerDaily(ScriptContext context, TPlayObject player)
        {
            return ScriptHookResult.Handled;
        }
    }
}
