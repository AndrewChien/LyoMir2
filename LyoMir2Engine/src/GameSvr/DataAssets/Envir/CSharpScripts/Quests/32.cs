using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/32.txt
    /// Key：Quests/32
    /// </summary>
    public sealed class Quest_32_e6aaf885 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/32")
            {
                ExpReward = 1100,
                GoldReward = 375,
            };

            quest.Description.Add("谢谢,我记得这个戒指还是我奶奶传下来的呢！");
            quest.Description.Add("请将这个礼物带回给{Bradly/LimeGreen}以此表达我的谢意吧");

            quest.TaskDescription.Add("将{蓝色药丸/LightSteelBlue}带回给{Bradly/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("蓝色药丸"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("黑色水晶项链"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("黑檀项链"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("黄色水晶项链"));

            registry.Quests.Register(quest);
        }
    }
}
