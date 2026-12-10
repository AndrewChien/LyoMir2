using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/108.txt
    /// Key：Quests/108
    /// </summary>
    public sealed class Quest_108_2c6b67ac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/108")
            {
                ExpReward = 90000,
                GoldReward = 90000,
            };

            quest.Description.Add("我真是蠢,我的令牌不知道被我丢到哪里去了.");
            quest.Description.Add("我只记得好像是在我前往{沙巴克/Yellow}的路上弄丢的,");
            quest.Description.Add("当时我被{僵尸/Crimson}包围了.");

            quest.TaskDescription.Add("寻找{沙巴克/Yellow}的密道,然后找到{比奇令牌/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("比奇令牌(3)"));

            registry.Quests.Register(quest);
        }
    }
}
