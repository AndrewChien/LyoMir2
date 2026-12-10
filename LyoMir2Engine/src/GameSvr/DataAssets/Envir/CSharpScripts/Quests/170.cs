using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/170.txt
    /// Key：Quests/170
    /// </summary>
    public sealed class Quest_170_e7fba4d7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/170")
            {
                ExpReward = 260000000,
            };

            quest.Description.Add("为了调查流淌神秘气息的 {咒魔神秘石/LightSteelBlue}");
            quest.Description.Add("从沙遗迹的");
            quest.Description.Add(" {咒魔术士/Crimson} ");
            quest.Description.Add(" {咒魔剑士/Crimson} ");
            quest.Description.Add(" {咒魔火弓师/Crimson} ");
            quest.Description.Add(" {咒魔风弓师/Crimson} ");
            quest.Description.Add("处搜寻100个 {咒魔神秘石/LightSteelBlue}");

            quest.TaskDescription.Add("收集100个 {咒魔神秘石/LightSteelBlue}");
            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("咒魔神秘石", count: 100));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("勇泉水"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("绽泉水"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("寒泉水"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("淡泉水"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("神泉水"));

            registry.Quests.Register(quest);
        }
    }
}
