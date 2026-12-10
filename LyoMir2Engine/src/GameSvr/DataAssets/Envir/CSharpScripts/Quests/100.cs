using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/100.txt
    /// Key：Quests/100
    /// </summary>
    public sealed class Quest_100_90add6e2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/100")
            {
                ExpReward = 110000,
                GoldReward = 110000,
            };

            quest.Description.Add("我们得到报告称,有一只强大的恶魔出没在{沃玛寺庙/Yellow}.");
            quest.Description.Add("请去消灭他和他的爪牙,");
            quest.Description.Add("然后前往皇宫门口找James复命!");

            quest.TaskDescription.Add("猎杀5只{沃玛勇士/Crimson}和1只{沃玛卫士/Crimson}");
            quest.TaskDescription.Add("然后取得它的{号角/LightSteelBlue}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("沃玛勇士", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("沃玛卫士"));

            quest.ItemTasks.Add(new QuestItemTaskDefinition("沃玛的号角"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("蓝翡翠挂坠"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("法师之戒"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("道德之戒"));

            registry.Quests.Register(quest);
        }
    }
}
