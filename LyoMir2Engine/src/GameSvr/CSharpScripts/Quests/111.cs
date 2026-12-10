using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/111.txt
    /// Key：Quests/111
    /// </summary>
    public sealed class Quest_111_d1eedeec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/111")
            {
                ExpReward = 27640,
                GoldReward = 55000,
            };

            quest.Description.Add("这里有很多{隐藏入口/Yellow}.");
            quest.Description.Add("他们似乎是通向地牢的通道,");
            quest.Description.Add("请搜索这些隐藏入口,并找到标示的柱子.");

            quest.TaskDescription.Add("搜索{沙巴克秘密通道/Yellow}然后找到柱子");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(521, message: "Find the WierdPillar"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(522, message: "Find the StrangePillar"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(523, message: "Find the MysteriousPillar"));

            registry.Quests.Register(quest);
        }
    }
}
