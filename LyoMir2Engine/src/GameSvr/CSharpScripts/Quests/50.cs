using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/50.txt
    /// Key：Quests/50
    /// </summary>
    public sealed class Quest_50_567526d8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/50")
            {
                ExpReward = 13710,
                GoldReward = 17400,
            };

            quest.Description.Add("你知道怎么去{夔龙城/Yellow}吗?");
            quest.Description.Add("我想送一本菜谱给夔龙城的{ButcherJim/LimeGreen}.");

            quest.TaskDescription.Add("前往{沃玛森林/Yellow}的北方,");
            quest.TaskDescription.Add("将{菜谱/LightSteelBlue}带给{夔龙城/Yellow}的{Jim/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("菜谱", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
