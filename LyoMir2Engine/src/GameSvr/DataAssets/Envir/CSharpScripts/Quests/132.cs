using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/132.txt
    /// Key：Quests/132
    /// </summary>
    public sealed class Quest_132_dcacff66 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/132")
            {
                ExpReward = 1540000,
                GoldReward = 1540000,
            };

            quest.TaskDescription.Add("猎杀各10只{风之牛魔/Crimson},{冰牛魔/Crimson},");
            quest.TaskDescription.Add("{电光牛魔/Crimson}和{火焰牛魔/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("风之牛魔", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("冰牛魔", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("电光牛魔", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("火焰牛魔", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
