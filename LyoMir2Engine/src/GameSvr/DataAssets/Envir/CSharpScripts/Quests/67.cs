using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/67.txt
    /// Key：Quests/67
    /// </summary>
    public sealed class Quest_67_17d45d8e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/67")
            {
                ExpReward = 30000,
                GoldReward = 19000,
            };

            quest.Description.Add("{碧蓝魔眼/Crimson}生活在{昆虫洞/Yellow}.");
            quest.Description.Add("这种昆虫的血可以提升药物的疗效.");
            quest.Description.Add("你能帮我带6份{虫血/LightSteelBlue}吗?");

            quest.TaskDescription.Add("在{昆虫洞/Yellow}杀掉{碧蓝魔眼/Crimson}");
            quest.TaskDescription.Add("然后收集6份{虫血/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("虫血", count: 6));

            registry.Quests.Register(quest);
        }
    }
}
