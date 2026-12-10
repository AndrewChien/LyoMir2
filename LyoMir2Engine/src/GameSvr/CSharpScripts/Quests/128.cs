using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/128.txt
    /// Key：Quests/128
    /// </summary>
    public sealed class Quest_128_61c4753e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/128")
            {
                ExpReward = 391200,
                GoldReward = 150000,
            };

            quest.Description.Add("你找到了潘夜之书!我不是在做梦吧!");

            quest.TaskDescription.Add("将{潘夜史书/LightSteelBlue}交还给{VillageChief/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("潘夜史书"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("战神宝盔"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("火之法袍"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("阴阳道袍"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("远古战甲"));

            registry.Quests.Register(quest);
        }
    }
}
