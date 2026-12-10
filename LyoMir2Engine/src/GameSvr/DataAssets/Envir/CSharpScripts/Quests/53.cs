using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/53.txt
    /// Key：Quests/53
    /// </summary>
    public sealed class Quest_53_90236ebc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/53")
            {
                ExpReward = 2195,
                GoldReward = 725,
            };

            quest.Description.Add("这是你需要的茶,快些喝吧,别凉了.");

            quest.TaskDescription.Add("将{食人花茶/LightSteelBlue}带给{MirGuide/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("食人花茶", count: 2));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("钢扣带"));

            registry.Quests.Register(quest);
        }
    }
}
