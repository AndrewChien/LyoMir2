using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/129.txt
    /// Key：Quests/129
    /// </summary>
    public sealed class Quest_129_7f05cb07 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/129")
            {
                ExpReward = 550000,
                GoldReward = 330000,
            };

            quest.Description.Add("请前往{赤月峡谷/Yellow}帮我收集一些材料.");

            quest.TaskDescription.Add("猎杀{月魔蜘蛛/Crimson}并收集10个{蝙蝠毒/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("蝙蝠毒", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
