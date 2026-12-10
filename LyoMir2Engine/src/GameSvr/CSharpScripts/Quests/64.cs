using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/64.txt
    /// Key：Quests/64
    /// </summary>
    public sealed class Quest_64_6dce3d7a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/64")
            {
                ExpReward = 18080,
                GoldReward = 4675,
            };

            quest.Description.Add("这具尸体似乎是{Vincent/LimeGreen}在一直寻找的.");
            quest.Description.Add("这个项链和{Vincent/LimeGreen}所描述的高度吻合.");

            quest.TaskDescription.Add("交还{老旧的项链/LightSteelBlue}给{Vincent/LimeGreen}.");

            quest.CarryItems.Add(new QuestItemTaskDefinition("老旧的项链"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("坚韧手套"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("魔法神镯"));

            registry.Quests.Register(quest);
        }
    }
}
