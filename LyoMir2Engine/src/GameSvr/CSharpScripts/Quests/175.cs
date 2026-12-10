using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/175.txt
    /// Key：Quests/175
    /// </summary>
    public sealed class Quest_175_f7f6f0fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/175")
            {
                ExpReward = 330000000,
            };

            quest.Description.Add("为了准备前往本国");
            quest.Description.Add("向 {夔龙城/Yellow} 的 {光辉团长/LimeGreen} 递交完成报告");

            quest.TaskDescription.Add("与夔龙城的光辉团长交谈");

            quest.SelectRewards.Add(new QuestItemRewardDefinition("圣水箱子"));

            registry.Quests.Register(quest);
        }
    }
}
