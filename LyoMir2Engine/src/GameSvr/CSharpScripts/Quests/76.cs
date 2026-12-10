using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/76.txt
    /// Key：Quests/76
    /// </summary>
    public sealed class Quest_76_e987aa9d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/76")
            {
                ExpReward = 23500,
                GoldReward = 23500,
            };

            quest.Description.Add("在矿区北部有一把及其稀有的血剑,");
            quest.Description.Add("你能帮我取回它吗?");

            quest.TaskDescription.Add("在{蛇谷矿区二层/Yellow}找到{变异尸王/Crimson}并杀掉它,");
            quest.TaskDescription.Add("然后取回{血匕/LightSteelBlue}");
            quest.TaskDescription.Add("（它在237:63附近游荡）");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("血匕"));

            registry.Quests.Register(quest);
        }
    }
}
