using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/116.txt
    /// Key：Quests/116
    /// </summary>
    public sealed class Quest_116_00e74eeb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/116")
            {
                ExpReward = 668800,
                GoldReward = 130000,
            };

            quest.Description.Add("请向{比奇省/Yellow}汇报这边的战果.");

            quest.TaskDescription.Add("向{SubjugationManager/LimeGreen}汇报");
            quest.TaskDescription.Add("他就在比奇城皇宫门口的池塘边上");

            quest.SelectRewards.Add(new QuestItemRewardDefinition("精锐炼狱"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("精锐魔杖"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("精锐银蛇"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("精锐双极刀"));

            registry.Quests.Register(quest);
        }
    }
}
