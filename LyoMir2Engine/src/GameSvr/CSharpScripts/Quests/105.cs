using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/105.txt
    /// Key：Quests/105
    /// </summary>
    public sealed class Quest_105_66f76f17 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/105")
            {
                ExpReward = 38010,
                GoldReward = 71250,
            };

            quest.Description.Add("哦....冒险者...我被困住了...");
            quest.Description.Add("我最后的记忆还停留在濒死的那一刻...");
            quest.Description.Add("其他的已经记不清了...");

            quest.TaskDescription.Add("调查为何{灵魂/LimeGreen}会在这里.");
            quest.TaskDescription.Add("在地牢二层西的27,37附近可以找到一些线索");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(524, message: "Find the LostSouls Body"));

            registry.Quests.Register(quest);
        }
    }
}
