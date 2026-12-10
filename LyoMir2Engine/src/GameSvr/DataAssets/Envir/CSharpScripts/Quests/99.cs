using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/99.txt
    /// Key：Quests/99
    /// </summary>
    public sealed class Quest_99_0b852352 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/99")
            {
                ExpReward = 41500,
                GoldReward = 41500,
            };

            quest.Description.Add("干的漂亮冒险者!");
            quest.Description.Add("但是我觉得我们应该更进一步去削弱怪物,");
            quest.Description.Add("看你的了!");

            quest.TaskDescription.Add("前往{沃玛寺庙/Yellow}猎杀10只{火焰沃玛/Crimson}和10只{沃玛军士/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("火焰沃玛", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("沃玛军士", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
