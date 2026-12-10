using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/80.txt
    /// Key：Quests/80
    /// </summary>
    public sealed class Quest_80_1c0c7c57 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/80")
            {
                ExpReward = 11910,
                GoldReward = 18000,
            };

            quest.Description.Add("一张卷轴,看起来很精致.");

            quest.TaskDescription.Add("将{隐藏的卷轴/LightSteelBlue}带给{Dr.Kim/LimeGreen}.");

            quest.CarryItems.Add(new QuestItemTaskDefinition("隐藏的卷轴", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
