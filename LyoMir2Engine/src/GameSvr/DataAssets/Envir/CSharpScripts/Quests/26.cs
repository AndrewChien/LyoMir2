using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/26.txt
    /// Key：Quests/26
    /// </summary>
    public sealed class Quest_26_4c1541bc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/26")
            {
                ExpReward = 2500,
                GoldReward = 725,
            };

            quest.Description.Add("村子附近的{毒蜘蛛/Crimson}越来越多,");
            quest.Description.Add("这种怪物的剧毒的解毒剂只能通过{毒药袋/LightSteelBlue}来制作");

            quest.TaskDescription.Add("消灭{毒蜘蛛/Crimson}并在它们的尸体上找到{毒药袋/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("毒药袋"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("兽皮腰带"));

            registry.Quests.Register(quest);
        }
    }
}
