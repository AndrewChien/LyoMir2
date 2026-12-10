using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/81.txt
    /// Key：Quests/81
    /// </summary>
    public sealed class Quest_81_c0aaf04d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/81")
            {
                ExpReward = 48000,
                GoldReward = 24000,
            };

            quest.Description.Add("旅行者,请回到{蛇谷矿区/Yellow}完成{隐藏的卷轴/LightSteelBlue}上的任务.");

            quest.TaskDescription.Add("猎杀{暗之萨满僵尸/Crimson}并找回{死亡之心/LightSteelBlue}");
            quest.TaskDescription.Add("这只怪物一般出现在蛇谷矿区二层的150:265附近");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("死亡之心"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("斩马"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("偃月刀"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("精锐降魔"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("黑铁刀"));

            registry.Quests.Register(quest);
        }
    }
}
