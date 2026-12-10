using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/73.txt
    /// Key：Quests/73
    /// </summary>
    public sealed class Quest_73_84fdcc59 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/73")
            {
                ExpReward = 9855,
                GoldReward = 14250,
            };

            quest.Description.Add("谢谢你,勇敢的冒险者.");
            quest.Description.Add("听说我的朋友{Soho/LimeGreen}还活着我很高兴.");
            quest.Description.Add("此外,我还有点别的事麻烦你.");

            quest.TaskDescription.Add("运送{怪物血/LightSteelBlue}给{毒蛇山谷/Yellow}的{Dr.Kim/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("怪物血", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
