using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/71.txt
    /// Key：Quests/71
    /// </summary>
    public sealed class Quest_71_037992a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/71")
            {
                ExpReward = 38000,
                GoldReward = 4750,
            };

            quest.Description.Add("太多的虫子了,我找不回我的背包.");
            quest.Description.Add("他们拿走了我所有的行李,你能帮我找回来吗?");

            quest.TaskDescription.Add("杀死{紫虎虫/Crimson},{虎虫/Crimson}和{碧蓝魔眼/Crimson}");
            quest.TaskDescription.Add("找回丢失的行李.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("采药手套"));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("采药工具"));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("绿草药", count: 5));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("坚硬凌风"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("黑檀神镯"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("道士神镯"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("丝绸宝鞋"));

            registry.Quests.Register(quest);
        }
    }
}
