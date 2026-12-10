using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/141.txt
    /// Key：Quests/141
    /// </summary>
    public sealed class Quest_141_c0bcb2d3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/141")
            {
                ExpReward = 65000,
                GoldReward = 50000,
            };

            quest.Description.Add("比奇省赏金任务：收集骷髅骨头");

            quest.TaskDescription.Add("前往{沃玛天然洞穴/Yellow}并收集{骷髅骨/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("骷髅骨", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
