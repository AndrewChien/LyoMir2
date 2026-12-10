using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/25.txt
    /// Key：Quests/25
    /// </summary>
    public sealed class Quest_25_5fc0d26d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/25")
            {
                ExpReward = 2250,
                GoldReward = 565,
            };

            quest.Description.Add("你好冒险家 感谢来访");
            quest.Description.Add("为了确保{沃玛森林/Yellow}的安全,");
            quest.Description.Add("我不得不向你们寻求帮助.");
            quest.Description.Add("从{比奇城/Yellow}来的路上,");
            quest.Description.Add("你可能已经见识到{食人花/Crimson}的厉害了");
            quest.Description.Add("我们需要消灭它们以确保来往商队的安全");

            quest.TaskDescription.Add("从{食人花/Crimson}的尸体上收集1个{食人花茎/LightSteelBlue}和1个{食人花树叶/LightSteelBlue},");
            quest.TaskDescription.Add("并交给{沃玛森林/Yellow}的{Merchant Jang/LimeGreen}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("食人花茎"));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("食人花树叶"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("钢手镯"));

            registry.Quests.Register(quest);
        }
    }
}
