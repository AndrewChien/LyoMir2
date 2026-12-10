using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/139.txt
    /// Key：Quests/139
    /// </summary>
    public sealed class Quest_139_0f84f8fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/139")
            {
                ExpReward = 105000,
                GoldReward = 60000,
            };

            quest.Description.Add("Thanks for the hard work!");
            quest.Description.Add("However there are still many dangerous monsters ");
            quest.Description.Add("in {RedCave/Yellow} The monsters {DreamDevourer/Crimson} ");
            quest.Description.Add("and {DarkSoulDevouer/Crimson} still roam the area. ");
            quest.Description.Add("These monsters have been troubing by ");
            quest.Description.Add("useing its abillties to stop the movement of our ");
            quest.Description.Add("people. Can you go rid these monsters for us?");

            quest.TaskDescription.Add("Travel to {RedCave/Yellow} and Eliminate 3 {DreamDevourer/Crimson} ");
            quest.TaskDescription.Add("and {DarkSoulDevourer/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("DreamDevourer", count: 3));
            quest.KillTasks.Add(new QuestKillTaskDefinition("DarkDevouer", count: 3));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("BoxofHolyWater(1)"));

            registry.Quests.Register(quest);
        }
    }
}
