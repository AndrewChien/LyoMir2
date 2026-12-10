using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/46.txt
    /// Key：Quests/46
    /// </summary>
    public sealed class Quest_46_3544dd1f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/46")
            {
                ExpReward = 7000,
                GoldReward = 1750,
            };

            quest.Description.Add("{天然洞穴/Yellow}位于{比奇省/Yellow}西部.");
            quest.Description.Add("这个洞穴里有很多厉害的怪物.");
            quest.Description.Add("那里好似一个黑暗的迷宫.");
            quest.Description.Add("你准备好去那里冒险了吗?");

            quest.TaskDescription.Add("在{天然洞穴/Yellow}猎杀{骷髅/Crimson}");
            quest.TaskDescription.Add("并收集5个{骷髅骨/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("骷髅骨", count: 5));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("六合"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("锋锐海魂"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("锋锐半月"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("锋锐军刀"));

            registry.Quests.Register(quest);
        }
    }
}
