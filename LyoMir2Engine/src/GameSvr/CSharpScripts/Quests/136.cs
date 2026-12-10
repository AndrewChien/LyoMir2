using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/136.txt
    /// Key：Quests/136
    /// </summary>
    public sealed class Quest_136_31bf1427 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/136")
            {
                ExpReward = 1780000,
                GoldReward = 1780000,
            };

            quest.Description.Add("进入{远古石墓/Yellow}然后收集{岩石标本/LightSteelBlue}");

            quest.TaskDescription.Add("杀死{远古红猪/Crimson},{远古黑猪/Crimson}和{远古白猪/Crimson}");
            quest.TaskDescription.Add("取得{岩石标本/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("岩石标本", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
