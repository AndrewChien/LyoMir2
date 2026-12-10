using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/92.txt
    /// Key：Quests/92
    /// </summary>
    public sealed class Quest_92_63d6e904 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/92")
            {
                ExpReward = 35500,
                GoldReward = 35500,
            };

            quest.Description.Add("这里还有很多怪物,请你帮我消灭一些");

            quest.TaskDescription.Add("消灭");
            quest.TaskDescription.Add("2只 {钢牙蜘蛛/Crimson} 和 {幻影蜘蛛/Crimson}");
            quest.TaskDescription.Add("3只 {花吻蜘蛛/Crimson} 和 {黑锷蜘蛛/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("钢牙蜘蛛", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("幻影蜘蛛", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("花吻蜘蛛", count: 3));
            quest.KillTasks.Add(new QuestKillTaskDefinition("黑锷蜘蛛", count: 3));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("战神盔甲(男)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("战神盔甲(女)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("恶魔长袍(男)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("恶魔长袍(女)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("幽灵战衣(男)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("幽灵战衣(女)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("炎红衣(男)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("炎红衣(女)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("魂魅神衣(男)"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("魂魅神衣(女)"));

            registry.Quests.Register(quest);
        }
    }
}
