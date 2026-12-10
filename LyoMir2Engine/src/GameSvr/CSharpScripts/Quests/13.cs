using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/13.txt
    /// Key：Quests/13
    /// </summary>
    public sealed class Quest_13_084a8db0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/13")
            {
                ExpReward = 240,
                GoldReward = 300,
            };

            quest.Description.Add("你好,年轻的冒险家.");
            quest.Description.Add("在这一带旅行时,你一定听过“高级道士”的名号吧?");
            quest.Description.Add("他是这片大陆上所有职业道士的领袖.");
            quest.Description.Add("我听说他最近在招徒弟,当然这可能只是谣言.");

            quest.TaskDescription.Add("与坐标429:475附近的{HighTaoist/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
