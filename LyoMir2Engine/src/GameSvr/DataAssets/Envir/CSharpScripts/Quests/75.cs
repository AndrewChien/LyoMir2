using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/75.txt
    /// Key：Quests/75
    /// </summary>
    public sealed class Quest_75_43d1b3bc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/75")
            {
                ExpReward = 24000,
                GoldReward = 24000,
            };

            quest.Description.Add("你听说过{蛇谷矿区/Yellow}吗?");
            quest.Description.Add("我要被里面传出的呼啸声折磨疯了.");

            quest.TaskDescription.Add("消灭5只{爬行僵尸/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("爬行僵尸", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
