using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/62.txt
    /// Key：Quests/62
    /// </summary>
    public sealed class Quest_62_9ff97015 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/62")
            {
                ExpReward = 15000,
                GoldReward = 3750,
            };

            quest.Description.Add("我想派你去杀些虫子,它们盘踞在{昆虫洞/Yellow}.");
            quest.Description.Add("这些虫子每天制造出来的噪音让我寝食难安,");
            quest.Description.Add("请帮帮我!");

            quest.TaskDescription.Add("猎杀5{虎虫/Crimson}和{紫虎虫/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("虎虫", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("紫虎虫", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("青铜束带"));

            registry.Quests.Register(quest);
        }
    }
}
