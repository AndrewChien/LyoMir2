using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/2.txt
    /// Key：Quests/2
    /// </summary>
    public sealed class Quest_2_ada93b75 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/2")
            {
                ExpReward = 100,
            };

            quest.Description.Add("我也想回送一份礼物给{允熙/LimeGreen} 以表达我的感激");
            quest.Description.Add("但这会儿我实在是忙的不可开交");
            quest.Description.Add("能帮我个忙吗?");

            quest.TaskDescription.Add("在 {稻草人/Crimson} 身上找到 {姜茶/LightSteelBlue}");
            quest.TaskDescription.Add("并交给{边界村/Yellow}的新手接待员{允熙/LimeGreen}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("姜茶"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("金项链"));

            registry.Quests.Register(quest);
        }
    }
}
