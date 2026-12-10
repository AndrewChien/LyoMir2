using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/126.txt
    /// Key：Quests/126
    /// </summary>
    public sealed class Quest_126_f143afd0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/126")
            {
                ExpReward = 391200,
            };

            quest.Description.Add("回到{道馆/Yellow}与{LeadTrainer/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
