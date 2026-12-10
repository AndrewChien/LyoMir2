using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/10.txt
    /// Key：Quests/10
    /// </summary>
    public sealed class Quest_10_6147db7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/10")
            {
                ExpReward = 240,
                GoldReward = 300,
            };

            quest.Description.Add("你好,年轻的冒险家.");
            quest.Description.Add("在这一带旅行时,你一定听过“高级法师”的名号吧?");
            quest.Description.Add("他是这片大陆上所有职业法师的领袖.");
            quest.Description.Add("我听说他最近在招徒弟,当然这可能只是谣言.");

            quest.TaskDescription.Add("与坐标314:474附近的{MasterMage/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
