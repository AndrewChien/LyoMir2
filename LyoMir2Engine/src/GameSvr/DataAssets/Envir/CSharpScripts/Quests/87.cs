using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/87.txt
    /// Key：Quests/87
    /// </summary>
    public sealed class Quest_87_2015a931 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/87")
            {
                ExpReward = 96500,
                GoldReward = 17500,
            };

            quest.Description.Add("这些货物几天前刚运走,");
            quest.Description.Add("她应该沿路去寻找丢失的货物了.");

            quest.TaskDescription.Add("找到迷路的马车.");

            registry.Quests.Register(quest);
        }
    }
}
