using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/Client.txt（当前为空）。
    /// 触发：客户端特殊 NPC 调用事件。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/ClientHooks")]
    public sealed class ClientHooks : IScriptModule
    {
        private const string QFunctionNpc = "Market_Def/QFunction-0";

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnClientEvent(OnClientEvent);
        }

        private static ScriptHookResult OnClientEvent(ScriptContext context, TPlayObject player, object payload)
        {
            if (payload is ClientEventPayload clientEvent
                && clientEvent.Kind == ClientEventKind.SpecialNpcClick)
            {
                return context.Api.OpenDefaultNpcPage(player, QFunctionNpc, "@main")
                    ? ScriptHookResult.Handled
                    : ScriptHookResult.Continue;
            }

            return ScriptHookResult.Handled;
        }
    }
}
