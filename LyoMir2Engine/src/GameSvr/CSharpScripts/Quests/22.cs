using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/22.txt
    /// Key：Quests/22
    /// </summary>
    public sealed class Quest_22_5735d064 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/22")
            {
                ExpReward = 1000,
                GoldReward = 250,
            };

            quest.Description.Add("最近我接到报告,附近的{森林雪人/Crimson}");
            quest.Description.Add("专挑新人勇士攻击.你认为你真的ok吗?");

            quest.TaskDescription.Add("消灭5个{森林雪人/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("森林雪人", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("精密吊坠"));

            registry.Quests.Register(quest);
        }
    }
}
