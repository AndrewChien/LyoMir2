using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/151.txt
    /// Key：Quests/151
    /// </summary>
    public sealed class Quest_151_412a39e2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/151")
            {
            };

            quest.Description.Add("深入{赤月峡谷/Yellow}猎杀{赤月恶魔/Crimson}.");

            quest.TaskDescription.Add("猎杀{赤月恶魔/Crimson}.");

            quest.CarryItems.Add(new QuestItemTaskDefinition("邪恶巨人油", count: 2));
            quest.CarryItems.Add(new QuestItemTaskDefinition("邪恶巨人心", count: 2));

            quest.KillTasks.Add(new QuestKillTaskDefinition("RedMoonEvil"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("赤血魔剑"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("赤血魔刀"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("RedMoonBow"));

            registry.Quests.Register(quest);
        }
    }
}
