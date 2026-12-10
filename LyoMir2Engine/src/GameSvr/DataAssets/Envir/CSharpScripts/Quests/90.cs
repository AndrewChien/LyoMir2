using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/90.txt
    /// Key：Quests/90
    /// </summary>
    public sealed class Quest_90_64c4a027 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/90")
            {
                ExpReward = 35000,
                GoldReward = 35000,
            };

            quest.Description.Add("再次前往{丛林迷宫/Yellow}采集一些{老树根/LightSteelBlue}.");

            quest.TaskDescription.Add("猎杀{幻影蜘蛛/Crimson},找到2个{老树根/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("老树根", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
