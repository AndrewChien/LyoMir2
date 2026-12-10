using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/78.txt
    /// Key：Quests/78
    /// </summary>
    public sealed class Quest_78_e7462a7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/78")
            {
                ExpReward = 48000,
                GoldReward = 24000,
            };

            quest.Description.Add("谢谢你旅行者");
            quest.Description.Add("从我 {儿子/LightSteelBlue} 的遗物中我发现");
            quest.Description.Add("他正在寻找埋藏在{蛇谷矿区/Yellow}中的财宝");
            quest.Description.Add("这件旧法袍上记录了他发现的线索");
            quest.Description.Add("请帮我去取回盒子中{失窃的金币/LightSteelBlue}");

            quest.TaskDescription.Add("打碎 {隐藏的盒子/Crimson} 取回失窃的金币");
            quest.TaskDescription.Add("它掉落在{蛇谷矿区二层/Yellow} 的35,303附近");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("失窃的金币"));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("黑色水晶戒指"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("蛇眼戒指"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("珍珠戒指"));

            registry.Quests.Register(quest);
        }
    }
}
