using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/133.txt
    /// Key：Quests/133
    /// </summary>
    public sealed class Quest_133_07ff58c0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/133")
            {
                ExpReward = 1550000,
                GoldReward = 1550000,
            };

            quest.TaskDescription.Add("猎杀15只{左护法/Crimson}和{右护法/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("左护法", count: 15));
            quest.KillTasks.Add(new QuestKillTaskDefinition("右护法", count: 15));

            registry.Quests.Register(quest);
        }
    }
}
