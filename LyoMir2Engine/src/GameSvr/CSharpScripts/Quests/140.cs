using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/140.txt
    /// Key：Quests/140
    /// </summary>
    public sealed class Quest_140_aab86a2f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/140")
            {
                ExpReward = 15000,
                GoldReward = 100000,
            };

            quest.Description.Add("比奇省赏金任务：收集栗子");

            quest.TaskDescription.Add("砍栗子树,收集5个{金栗子/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("金栗子", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
