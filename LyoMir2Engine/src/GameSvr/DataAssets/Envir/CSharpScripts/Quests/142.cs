using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/142.txt
    /// Key：Quests/142
    /// </summary>
    public sealed class Quest_142_363d7e8a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/142")
            {
                ExpReward = 100000,
                GoldReward = 250000,
            };

            quest.Description.Add("盟重省悬赏任务");

            quest.TaskDescription.Add("前往{石墓/Yellow}击杀{野猪/Crimson}并收集{野猪牙/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("野猪牙", count: 15));

            registry.Quests.Register(quest);
        }
    }
}
