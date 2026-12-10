using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/118.txt
    /// Key：Quests/118
    /// </summary>
    public sealed class Quest_118_e04bc513 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/118")
            {
                ExpReward = 300000,
                GoldReward = 150000,
            };

            quest.Description.Add("你好冒险者,我们正在努力将{僵尸/Crimson}赶回山洞,");
            quest.Description.Add("你能助我们一臂之力吗?");

            quest.TaskDescription.Add("在{道馆矿区/Yellow}猎杀{被诅咒的僵尸/Crimson},");
            quest.TaskDescription.Add("{石化僵尸/Crimson}和{游荡恶鬼/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("被诅咒的僵尸", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("石化僵尸", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("游荡恶鬼", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
