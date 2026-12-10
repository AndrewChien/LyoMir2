using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/38.txt
    /// Key：Quests/38
    /// </summary>
    public sealed class Quest_38_7b97afe5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/38")
            {
                ExpReward = 5000,
                GoldReward = 1250,
            };

            quest.Description.Add("你好旅行者.我还需要一些水果来酿酒.");
            quest.Description.Add("你能帮我收集5{乌木果实/LightSteelBlue}吗？");

            quest.TaskDescription.Add("收集5{乌木果实/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("乌木果实", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("纯铜头盔"));

            registry.Quests.Register(quest);
        }
    }
}
