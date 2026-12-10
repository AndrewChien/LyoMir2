using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/114.txt
    /// Key：Quests/114
    /// </summary>
    public sealed class Quest_114_06af7422 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/114")
            {
                ExpReward = 135000,
                GoldReward = 135000,
            };

            quest.Description.Add("欢迎来到{梦村土城/Yellow}.");
            quest.Description.Add("我们收到报告说,有人被野猪攻击了,");
            quest.Description.Add("据说这些怪物生活在{石墓/Yellow},");
            quest.Description.Add("你能帮我消灭一些吗?");

            quest.TaskDescription.Add("前往{石墓/Yellow}消灭5只{黑野猪/Crimson}和5只{红野猪/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("黑野猪", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("红野猪", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
