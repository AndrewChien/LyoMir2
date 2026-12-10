using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/49.txt
    /// Key：Quests/49
    /// </summary>
    public sealed class Quest_49_a4ea1067 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/49")
            {
                ExpReward = 7500,
                GoldReward = 1875,
            };

            quest.Description.Add("你感受到离{比奇城/Yellow}越来越近的危险了吗?");
            quest.Description.Add("{骷髅军团/Crimson}就要入侵了.");
            quest.Description.Add("我们的探报说{骷髅/Crimson}的数量不断的在增加.");
            quest.Description.Add("你能猎杀他们并收集一些{骷髅/Crimson}来嘛?");
            quest.Description.Add("这样会让{比奇省/Yellow}更加安全.");

            quest.TaskDescription.Add("猎杀10只{骷髅/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("骷髅", count: 10));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("幻魔头盔"));

            registry.Quests.Register(quest);
        }
    }
}
