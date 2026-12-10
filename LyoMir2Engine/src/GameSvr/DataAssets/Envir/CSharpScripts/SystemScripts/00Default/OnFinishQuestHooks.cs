using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/SystemScripts/00Default/OnFinishQuests.txt。
    /// 当前对照脚本未定义可直接命中的完成任务逻辑，先保留空处理入口。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/OnFinishQuestHooks")]
    public sealed class OnFinishQuestHooks : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterOnPlayerFinishQuest(OnPlayerFinishQuest);
        }

        private static ScriptHookResult OnPlayerFinishQuest(ScriptContext context, TPlayObject player, int questIndex)
        {
            return ScriptHookResult.Handled;
        }
    }
}
