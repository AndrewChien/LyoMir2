using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/96.txt
    /// Key：Quests/96
    /// </summary>
    public sealed class Quest_96_6049c211 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/96")
            {
                ExpReward = 41000,
                GoldReward = 41000,
            };

            quest.Description.Add("{Butcher/LimeGreen}在{沃玛村/Yellow}开了一家新店,");
            quest.Description.Add("他似乎需要一些帮助.");

            quest.TaskDescription.Add("猎杀{沃玛军士/Crimson}收集5个{牛肋排/LightSteelBlue}");
            quest.TaskDescription.Add("然后回到{沃玛村/Yellow},将牛肋排带给{Butcher/LimeGreen}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("牛肋排", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
