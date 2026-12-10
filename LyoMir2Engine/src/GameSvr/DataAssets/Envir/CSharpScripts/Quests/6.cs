using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/6.txt
    /// Key：Quests/6
    /// </summary>
    public sealed class Quest_6_13be98fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/6")
            {
                ExpReward = 750,
                GoldReward = 190,
            };

            quest.Description.Add("冒险家...我还是觉得外面太危险了.");
            quest.Description.Add("你能再帮我个忙吗?");

            quest.TaskDescription.Add("消灭5只{多钩猫/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("多钩猫", count: 5));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("青铜剑"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("虎牙刀1"));

            registry.Quests.Register(quest);
        }
    }
}
