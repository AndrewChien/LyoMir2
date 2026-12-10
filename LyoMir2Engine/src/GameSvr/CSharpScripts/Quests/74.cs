using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/74.txt
    /// Key：Quests/74
    /// </summary>
    public sealed class Quest_74_f8d941d3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/74")
            {
                ExpReward = 24500,
                GoldReward = 24500,
            };

            quest.Description.Add("冒险者,请前往{蛇谷矿区/Yellow}消灭里面潜在的威胁.");

            quest.TaskDescription.Add("消灭5只{石肤僵尸/Crimson}和5只{蹒跚僵尸/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("石肤僵尸", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("蹒跚僵尸", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
