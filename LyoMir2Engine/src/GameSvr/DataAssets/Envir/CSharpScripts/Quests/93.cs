using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/93.txt
    /// Key：Quests/93
    /// </summary>
    public sealed class Quest_93_d26d5171 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/93")
            {
                ExpReward = 19300,
                GoldReward = 35000,
            };

            quest.Description.Add("我们有一名学员走失了,请帮我找到他");
            quest.Description.Add("据说有人最后一次见到他是在{丛林迷宫/Yellow}");
            quest.Description.Add("的36:368附近");

            quest.TaskDescription.Add("找到丢失的学员");

            registry.Quests.Register(quest);
        }
    }
}
