using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/123.txt
    /// Key：Quests/123
    /// </summary>
    public sealed class Quest_123_575305f3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/123")
            {
                ExpReward = 390000,
                GoldReward = 190000,
            };

            quest.Description.Add("山洞里还有很多强大的怪物.");
            quest.Description.Add("{骷髅刀斧手/Crimson}就是其中的一种,");
            quest.Description.Add("请帮我消灭它们.");

            quest.TaskDescription.Add("回到洞窟,消灭10只{骷髅刀斧手/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("骷髅刀斧手", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
