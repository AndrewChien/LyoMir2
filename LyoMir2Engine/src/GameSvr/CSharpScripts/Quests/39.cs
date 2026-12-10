using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/39.txt
    /// Key：Quests/39
    /// </summary>
    public sealed class Quest_39_a5157b6e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/39")
            {
                ExpReward = 3285,
                GoldReward = 4500,
            };

            quest.Description.Add("我的祖父生活在{沃玛森林/Yellow}.");
            quest.Description.Add("现在我太忙了,没有时间拜访他.");
            quest.Description.Add("你能去帮我拜访{MasterShok/LimeGreen}");
            quest.Description.Add("看看他在忙些什么吗?");

            quest.TaskDescription.Add("拜访{MasterShok/LimeGreen}");
            quest.TaskDescription.Add("他的坐标在{沃玛森林/Yellow}的312:73");

            registry.Quests.Register(quest);
        }
    }
}
