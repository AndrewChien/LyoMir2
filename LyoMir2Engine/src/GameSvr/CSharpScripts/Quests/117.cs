using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/117.txt
    /// Key：Quests/117
    /// </summary>
    public sealed class Quest_117_f1a89a3f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/117")
            {
                ExpReward = 41440,
                GoldReward = 77500,
            };

            quest.Description.Add("与{CaveGuide/LimeGreen}交谈,");
            quest.Description.Add("他就在{道馆矿区/Yellow}洞口");

            quest.TaskDescription.Add("前往{道馆/Yellow}西部的{道馆矿区/Yellow}洞口");
            quest.TaskDescription.Add("与{CaveGuide/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
