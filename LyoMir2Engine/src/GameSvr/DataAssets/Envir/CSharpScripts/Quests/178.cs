using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/178.txt
    /// Key：Quests/178
    /// </summary>
    public sealed class Quest_178_1acec031 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/178")
            {
                ExpReward = 330000000,
            };

            quest.Description.Add("为调配 {雪白县/Yellow} 村子的生活用品");
            quest.Description.Add("分别击杀");
            quest.Description.Add("{冰原鬼/Crimson} 200只");
            quest.Description.Add("{冰原鬼弓士/Crimson} 200只");
            quest.Description.Add("{冰原鬼兵/Crimson} 200只");
            quest.Description.Add("{雪恶鬼/Crimson} 200只");
            quest.Description.Add("{恶鬼/Crimson} 200只");
            quest.Description.Add("{雪狼/Crimson} 200只");
            quest.Description.Add("并向阵地队长 {周律/LimeGreen} 报告");

            quest.KillTasks.Add(new QuestKillTaskDefinition("冰原鬼兵", count: 200));
            quest.KillTasks.Add(new QuestKillTaskDefinition("冰原鬼弓士", count: 200));
            quest.KillTasks.Add(new QuestKillTaskDefinition("冰原鬼", count: 200));
            quest.KillTasks.Add(new QuestKillTaskDefinition("雪恶鬼", count: 200));
            quest.KillTasks.Add(new QuestKillTaskDefinition("恶鬼", count: 200));
            quest.KillTasks.Add(new QuestKillTaskDefinition("雪狼", count: 200));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("祝融石碎片箱"));

            registry.Quests.Register(quest);
        }
    }
}
