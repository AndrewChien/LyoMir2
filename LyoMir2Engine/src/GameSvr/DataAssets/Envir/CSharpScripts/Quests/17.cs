using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/17.txt
    /// Key：Quests/17
    /// </summary>
    public sealed class Quest_17_18145346 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/17")
            {
                ExpReward = 900,
                GoldReward = 225,
            };

            quest.Description.Add("{Assistant Jane/LimeGreen}介绍你过来的? ");
            quest.Description.Add("我倒是不能直接拒绝他推荐过来的人,");
            quest.Description.Add("但也不是随便来个阿猫阿狗就能成为我的弟子. ");
            quest.Description.Add("你能通过我的试炼再说吧.");

            quest.TaskDescription.Add("消灭5个{半兽人/Crimson}和5个{钉耙猫/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("半兽人", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("钉耙猫", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("旧布鞋"));
            quest.FixedRewards.Add(new QuestItemRewardDefinition("绝命剑法"));

            registry.Quests.Register(quest);
        }
    }
}
