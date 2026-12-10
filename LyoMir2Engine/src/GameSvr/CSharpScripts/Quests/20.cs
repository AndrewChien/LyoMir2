using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/20.txt
    /// Key：Quests/20
    /// </summary>
    public sealed class Quest_20_b3c87dc9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/20")
            {
                ExpReward = 900,
                GoldReward = 225,
            };

            quest.Description.Add("一名被推荐的人?当然这只是第一步.");
            quest.Description.Add("我们要的是能对这场战争有帮助的人.");
            quest.Description.Add("不是随便来个阿猫阿狗都能加入战斗的.");
            quest.Description.Add("请先证明你自己吧.");

            quest.TaskDescription.Add("消灭5个{Oma/Crimson}和5个{RakingCat/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("Oma", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("RakingCat", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("旧布鞋"));
            quest.FixedRewards.Add(new QuestItemRewardDefinition("Focus"));

            registry.Quests.Register(quest);
        }
    }
}
