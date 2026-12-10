using GameSvr.Scripting;

namespace LomScripts.Quests
{
    /// <summary>
    /// 示例：对齐 Envir/Quests/1.txt
    /// Key：Quests/1
    /// </summary>
    public sealed class Quest1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/1")
            {
                ExpReward = 50,
            };

            quest.Description.Add("年轻的旅者,欢迎来到 {边界村/Yellow}");
            quest.Description.Add("在开始你的旅途之前,能否先帮我个小忙? ");

            quest.TaskDescription.Add("把{食人花树叶/LightSteelBlue}捎给制造尚宫的{幼贞/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("食人花树叶"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("体力恢复药", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
