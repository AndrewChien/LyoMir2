using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/130.txt
    /// Key：Quests/130
    /// </summary>
    public sealed class Quest_130_718b689d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/130")
            {
                ExpReward = 600000,
                GoldReward = 400000,
            };

            quest.Description.Add("你喜欢赏金任务吗?");

            quest.TaskDescription.Add("在赤月峡谷中找到并击杀{邪恶巨人/LightSteelBlue}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("邪恶巨人"));

            registry.Quests.Register(quest);
        }
    }
}
