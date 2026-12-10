using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/147.txt
    /// Key：Quests/147
    /// </summary>
    public sealed class Quest_147_6ab777f3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/147")
            {
            };

            quest.Description.Add("聆听{Abel/LimeGreen}的故事.");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(531, message: "Listen to Abel's Story"));

            registry.Quests.Register(quest);
        }
    }
}
