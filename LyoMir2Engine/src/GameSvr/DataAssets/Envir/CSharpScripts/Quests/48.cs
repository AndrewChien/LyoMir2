using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/48.txt
    /// Key：Quests/48
    /// </summary>
    public sealed class Quest_48_ef2e9a38 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/48")
            {
                ExpReward = 8500,
                GoldReward = 8500,
            };

            quest.Description.Add("{边界村/Yellow}遇到大麻烦了!");
            quest.Description.Add("越来越多的守卫投入到了保卫战之中,伤亡惨重.");
            quest.Description.Add("{我/LimeGreen}现在急需要一些{遗物/LightSteelBlue}去治疗他们.");

            quest.TaskDescription.Add("猎杀{洞蛆/Crimson}收集5个{遗物/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("遗物", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
