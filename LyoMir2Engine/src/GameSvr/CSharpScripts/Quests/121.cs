using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/121.txt
    /// Key：Quests/121
    /// </summary>
    public sealed class Quest_121_8314e901 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/121")
            {
                ExpReward = 385000,
                GoldReward = 185000,
            };

            quest.Description.Add("我们最近遭到了怪物猛烈的攻击,你能帮帮我们吗?");

            quest.TaskDescription.Add("前往潘夜岛并杀死10只{恶灵僵尸/Crimson}和5只{恶灵尸王/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("恶灵僵尸", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("恶灵尸王", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
