using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/113.txt
    /// Key：Quests/113
    /// </summary>
    public sealed class Quest_113_a891d495 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/113")
            {
                ExpReward = 125000,
                GoldReward = 125000,
            };

            quest.Description.Add("最近一段时间,{梦村土城/Yellow}突然出现了好多虫子.");
            quest.Description.Add("我已经被它们制造出的噪音折磨疯了,");
            quest.Description.Add("请帮我消灭它们.");

            quest.TaskDescription.Add("前往{石墓/Yellow}猎杀5只{黑色恶蛆/Crimson}和{楔蛾/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("黑色恶蛆", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("楔蛾", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
