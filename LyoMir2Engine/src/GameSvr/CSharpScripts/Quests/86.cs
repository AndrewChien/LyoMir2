using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/86.txt
    /// Key：Quests/86
    /// </summary>
    public sealed class Quest_86_a8597d09 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/86")
            {
                ExpReward = 14475,
                GoldReward = 26250,
            };

            quest.Description.Add("旅行者,能帮我个忙吗?");
            quest.Description.Add("我曾经向{美丽/LimeGreen}下过一个订单");
            quest.Description.Add("她就在{比奇城/Yellow}的服装店工作");
            quest.Description.Add("但是这已经是很久之前的事了,你可以帮我跑一趟吗?");

            quest.TaskDescription.Add("前往{比奇城/Yellow}与{Ann/美丽Green}交谈");

            registry.Quests.Register(quest);
        }
    }
}
