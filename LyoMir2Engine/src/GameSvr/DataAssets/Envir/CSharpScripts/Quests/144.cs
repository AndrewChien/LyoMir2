using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/144.txt
    /// Key：Quests/144
    /// </summary>
    public sealed class Quest_144_66d02a06 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/144")
            {
            };

            quest.Description.Add("前往 {丛林迷宫/Yellow} 猎杀 {幻影蜘蛛/Crimson} ");
            quest.Description.Add("然后回去找{道馆/Yellow} 的馆长 {天尊/LimeGreen}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("幻影蜘蛛", message: "杀死一只幻影蜘蛛"));

            registry.Quests.Register(quest);
        }
    }
}
