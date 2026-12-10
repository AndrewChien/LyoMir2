using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/107.txt
    /// Key：Quests/107
    /// </summary>
    public sealed class Quest_107_e171802a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/107")
            {
                ExpReward = 380100,
                GoldReward = 178100,
            };

            quest.Description.Add("请将我的{生命之石/LightSteelBlue}带给我的女儿{Rachel/LimeGreen}.");
            quest.Description.Add("她会理解我的用意的.");
            quest.Description.Add("谢谢你冒险者,现在我可以安心了.");

            quest.TaskDescription.Add("把{老旧的项链/LightSteelBlue}带给{Rachel/LimeGreen}");
            quest.TaskDescription.Add("她在{盟重省/Yellow}的首饰店");

            quest.CarryItems.Add(new QuestItemTaskDefinition("老旧的项链"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("固魂靴"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("幽灵吊坠"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("显微镜"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("潇湘笛"));

            registry.Quests.Register(quest);
        }
    }
}
