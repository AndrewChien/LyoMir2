using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/112.txt
    /// Key：Quests/112
    /// </summary>
    public sealed class Quest_112_88d5ba27 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/112")
            {
                ExpReward = 110000,
                GoldReward = 27500,
            };

            quest.Description.Add("看来传言是真的.");
            quest.Description.Add("请回到{隐藏入口/Yellow}猎杀一些{爬行僵尸/Crimson}.");

            quest.TaskDescription.Add("猎杀5只{爬行僵尸/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("爬行僵尸", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("降魔环"));

            registry.Quests.Register(quest);
        }
    }
}
