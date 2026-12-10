using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/154.txt
    /// Key：Quests/154
    /// </summary>
    public sealed class Quest_154_7f986438 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/154")
            {
                ExpReward = 550,
                CreditReward = 150,
            };

            quest.Description.Add("The {Emperor/LIMEGREEN} is under my protection.");
            quest.Description.Add("The morale of the City is desire. 证明你是有价值的");
            quest.Description.Add(" ");

            quest.TaskDescription.Add("Spread good morale about the {Emperor/LIMEGREEN} in the ");
            quest.TaskDescription.Add("City. And I will accompany you to give him ");
            quest.TaskDescription.Add("the status of the current morale.");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(539, message: "Spread morale of the Emperor"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(540, message: "Spread morale of the Emperor"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(541, message: "Spread morale of the Emperor"));

            registry.Quests.Register(quest);
        }
    }
}
