using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/23.txt
    /// Key：Quests/23
    /// </summary>
    public sealed class Quest_23_109b121d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/23")
            {
                ExpReward = 1500,
                GoldReward = 415,
            };

            quest.Description.Add("最近{比奇城/Yellow}和周边村庄附近");
            quest.Description.Add("出现了一些叫做{半兽人/Crimson}的怪物.");
            quest.Description.Add("他们非常强壮残忍,并且不断的袭击往来的商队,");
            quest.Description.Add("你能帮我们消除威胁吗?");

            quest.TaskDescription.Add("请消灭一些{半兽人/Crimson}并带回5个{兽人牙齿/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("兽人牙齿", count: 5));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("青铜短剑"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("青铜虎牙刀"));

            registry.Quests.Register(quest);
        }
    }
}
