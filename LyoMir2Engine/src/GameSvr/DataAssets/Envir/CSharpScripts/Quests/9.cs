using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/9.txt
    /// Key：Quests/9
    /// </summary>
    public sealed class Quest_9_b7d24239 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/9")
            {
                ExpReward = 240,
                GoldReward = 300,
            };

            quest.Description.Add("现在你终于看起来像个训练有素的战士了.");
            quest.Description.Add("我已经让{MirGuide Peter/LimeGreen}给你安排了一些活儿.");
            quest.Description.Add("去吧,好好干,他不会亏待你的.");

            quest.TaskDescription.Add("与坐标335:275附近的{MirGuide Peter/LimeGreen} 交谈.");

            registry.Quests.Register(quest);
        }
    }
}
