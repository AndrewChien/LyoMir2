using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/24.txt
    /// Key：Quests/24
    /// </summary>
    public sealed class Quest_24_b49c15c7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/24")
            {
                ExpReward = 600,
                GoldReward = 1000,
            };

            quest.Description.Add("{Blacksmith Jang/LimeGreen}需要一些帮助.");
            quest.Description.Add("他住在{沃玛森林/Yellow}的北方,你可以顺着城西北的");
            quest.Description.Add("小路一路向北,就能到达{沃玛村/Yellow}.");
            quest.Description.Add("请你去帮帮他好吗?");

            quest.TaskDescription.Add("前往{沃玛森林/Yellow}找到{Jang/LimeGreen}并和他谈谈.");

            registry.Quests.Register(quest);
        }
    }
}
