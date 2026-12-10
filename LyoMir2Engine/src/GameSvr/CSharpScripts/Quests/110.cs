using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/110.txt
    /// Key：Quests/110
    /// </summary>
    public sealed class Quest_110_64c4b522 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/110")
            {
                ExpReward = 16580,
                GoldReward = 33000,
            };

            quest.Description.Add("拜访{沙巴克/Yellow}并与{Mr.Wang/LimeGreen}谈谈");

            registry.Quests.Register(quest);
        }
    }
}
