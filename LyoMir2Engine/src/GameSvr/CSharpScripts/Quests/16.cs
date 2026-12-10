using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/16.txt
    /// Key：Quests/16
    /// </summary>
    public sealed class Quest_16_c1dd1ac6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/16")
            {
                ExpReward = 240,
                GoldReward = 300,
            };

            quest.Description.Add("你好,年轻的冒险家.");
            quest.Description.Add("在这一带旅行时,你一定听过“高级刺客”的名号吧?");
            quest.Description.Add("他是这片大陆上所有职业刺客的领袖.");
            quest.Description.Add("我听说他最近在招徒弟,当然这可能只是谣言.");

            quest.TaskDescription.Add("与坐标101:411附近的{HighAssassin/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
