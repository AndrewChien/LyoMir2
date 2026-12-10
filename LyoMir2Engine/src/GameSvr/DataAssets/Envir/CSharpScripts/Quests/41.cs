using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/41.txt
    /// Key：Quests/41
    /// </summary>
    public sealed class Quest_41_1ee48ec0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/41")
            {
                ExpReward = 4380,
                GoldReward = 1500,
            };

            quest.Description.Add("你是受我孙女之托来的?");
            quest.Description.Add("她去{比奇城/Yellow}赚钱了.");
            quest.Description.Add("我听说她在肉店工作,");
            quest.Description.Add("你能帮我回访一下她告诉她我的近况吗?");

            quest.TaskDescription.Add("与{Sarah/LimeGreen}交谈,她就在{比奇城/Yellow}肉店.");

            quest.CompletionDescription.Add("谢谢你旅行者.我还在为我的祖父而担心");

            quest.FixedRewards.Add(new QuestItemRewardDefinition("硬皮鞋"));

            registry.Quests.Register(quest);
        }
    }
}
