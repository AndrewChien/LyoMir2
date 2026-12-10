using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/3.txt
    /// Key：Quests/3
    /// </summary>
    public sealed class Quest_3_58b10e40 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/3")
            {
                ExpReward = 150,
            };

            quest.Description.Add("你好,旅行者");
            quest.Description.Add("边界村 {肉店/LimeGreen} 正在寻求帮助");
            quest.Description.Add("我想他一定是遇上麻烦事了");

            quest.TaskDescription.Add("在坐标 293:603 附近找到 {金老板/LimeGreen}");

            quest.SelectRewards.Add(new QuestItemRewardDefinition("锋锐之匕"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("猛虎刀"));

            registry.Quests.Register(quest);
        }
    }
}
