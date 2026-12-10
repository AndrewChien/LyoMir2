using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/125.txt
    /// Key：Quests/125
    /// </summary>
    public sealed class Quest_125_b73429bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/125")
            {
                ExpReward = 391200,
            };

            quest.Description.Add("村长{半老/LimeGreen} 有些事麻烦你。");

            quest.TaskDescription.Add("与村长{半老/LimeGreen} 交谈,");
            quest.TaskDescription.Add("他就在{潘夜岛/Yellow} 安全区旁的小屋中。");

            registry.Quests.Register(quest);
        }
    }
}
