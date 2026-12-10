using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/131.txt
    /// Key：Quests/131
    /// </summary>
    public sealed class Quest_131_b3e09ccb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/131")
            {
                ExpReward = 600000,
                GoldReward = 600000,
            };

            quest.TaskDescription.Add("前往东南方的{般若神殿/Yellow}然后击杀15只{牛头魔/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("牛头魔", count: 15));

            registry.Quests.Register(quest);
        }
    }
}
