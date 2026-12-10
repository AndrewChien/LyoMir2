using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/145.txt
    /// Key：Quests/145
    /// </summary>
    public sealed class Quest_145_f965f26f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/145")
            {
            };

            quest.Description.Add("聆听{Perry/LimeGreen}的故事...");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(529, message: "Listen to Perry's Story"));

            registry.Quests.Register(quest);
        }
    }
}
