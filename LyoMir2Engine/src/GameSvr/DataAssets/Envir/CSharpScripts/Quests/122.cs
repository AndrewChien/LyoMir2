using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/122.txt
    /// Key：Quests/122
    /// </summary>
    public sealed class Quest_122_84fede02 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/122")
            {
                ExpReward = 395000,
                GoldReward = 195000,
            };

            quest.Description.Add("{骨魔洞/Yellow}曾是勇士与恶魔的战斗之地.");
            quest.Description.Add("但是最近我们发现,");
            quest.Description.Add("这山洞中战死的勇士都被恶灵之力转化成了白骨,");
            quest.Description.Add("这对我们造成了很大的威胁.");
            quest.Description.Add("请前往并消灭这些白骨,让勇士们安息.");

            quest.TaskDescription.Add("前往东方的{骨魔洞/Yellow},");
            quest.TaskDescription.Add("猎杀10只{骷髅弓箭手/Crimson}和10只{骷髅长枪兵/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("骷髅弓箭手", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("骷髅长枪兵", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
