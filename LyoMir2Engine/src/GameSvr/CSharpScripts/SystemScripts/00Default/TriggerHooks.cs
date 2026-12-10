using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/Trigger.txt（当前为空）。
    /// 运行期触发点尚未全量映射，先提供可注册的 C# 入口。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/TriggerHooks")]
    public sealed class TriggerHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerTrigger(OnPlayerTrigger);
        }

        private static ScriptHookResult OnPlayerTrigger(ScriptContext context, TPlayObject player, string triggerKey)
        {
            return ScriptHookResult.Handled;
        }
    }
}
