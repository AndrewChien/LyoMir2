using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/119.txt
    /// Key：Quests/119
    /// </summary>
    public sealed class Quest_119_84ef6656 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/119")
            {
                ExpReward = 451800,
                GoldReward = 24220,
            };

            quest.Description.Add("请向{BichonExaminer/LimeGreen}回复.");

            quest.TaskDescription.Add("与{BichonExaminer/LimeGreen}交谈,他在{比奇城/Yellow}的桥头");

            quest.FixedRewards.Add(new QuestItemRewardDefinition("黑铁之镯"));

            registry.Quests.Register(quest);
        }
    }
}
