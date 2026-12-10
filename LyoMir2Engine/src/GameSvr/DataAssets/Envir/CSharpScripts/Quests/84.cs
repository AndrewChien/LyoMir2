using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/84.txt
    /// Key：Quests/84
    /// </summary>
    public sealed class Quest_84_122feae2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/84")
            {
                ExpReward = 59000,
                GoldReward = 29500,
            };

            quest.Description.Add("你听说过{丛林迷宫/Yellow}吗?");
            quest.Description.Add("那里是收集资源的好地方!");
            quest.Description.Add("请去那里帮我收集一些材料回来.");

            quest.TaskDescription.Add("猎杀{黑锷蜘蛛/Crimson}");
            quest.TaskDescription.Add("收集5个{红线/LightSteelBlue}和{黑线/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("红线", count: 5));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("黑线", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
