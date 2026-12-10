using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/5.txt
    /// Key：Quests/5
    /// </summary>
    public sealed class Quest_5_239fb316 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/5")
            {
                ExpReward = 600,
                GoldReward = 150,
            };

            quest.Description.Add("年轻的冒险者,我的名字叫{徳寿/LimeGreen}.");
            quest.Description.Add("现在村外的怪物太泛滥,我都不敢去{比奇城/Yellow}了.");
            quest.Description.Add("你能帮我消灭一些怪物吗?");

            quest.TaskDescription.Add("消灭5只{鹿/Crimson}和5只{稻草人/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("鹿", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("稻草人", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("铁手镯"));

            registry.Quests.Register(quest);
        }
    }
}
