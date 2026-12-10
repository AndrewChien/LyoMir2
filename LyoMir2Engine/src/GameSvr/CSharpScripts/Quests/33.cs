using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/33.txt
    /// Key：Quests/33
    /// </summary>
    public sealed class Quest_33_b15b42ab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/33")
            {
                ExpReward = 5000,
                GoldReward = 1250,
            };

            quest.Description.Add("请帮帮我. 这附近都是蛇,对于初来乍到的我实在不是一个好消息! ");
            quest.Description.Add("现在我被这些蛇弄得寝不安眠,似乎它们就在我的床下!");

            quest.TaskDescription.Add("猎杀5只{红蛇/Crimson} 和 {虎蛇/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("虎蛇", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("红蛇", count: 5));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("坚实盔甲"));

            registry.Quests.Register(quest);
        }
    }
}
