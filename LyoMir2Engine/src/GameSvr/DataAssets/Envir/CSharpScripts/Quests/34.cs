using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/34.txt
    /// Key：Quests/34
    /// </summary>
    public sealed class Quest_34_7f4edc10 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/34")
            {
                ExpReward = 2690,
                GoldReward = 4000,
            };

            quest.Description.Add("你最近有回{比奇城/Yellow}的计划吗? ");
            quest.Description.Add("如果你有这个打算,能帮忙把{秘方/LightSteelBlue}带给{工艺夫人/LimeGreen}吗? ");
            quest.Description.Add("我听说{工艺夫人/LimeGreen}就在{比奇城/Yellow} ");
            quest.Description.Add("她很想要{秘方/LightSteelBlue},但我暂时走不开");

            quest.TaskDescription.Add("请将物品带给{比奇城/Yellow}的 {工艺夫人/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("秘方", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
