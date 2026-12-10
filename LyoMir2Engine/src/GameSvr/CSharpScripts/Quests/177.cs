using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/177.txt
    /// Key：Quests/177
    /// </summary>
    public sealed class Quest_177_25019455 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/177")
            {
                ExpReward = 333000000,
            };

            quest.Description.Add("穿过本国通路");
            quest.Description.Add("拜见 {雪白县/Yellow} 的阵地队长 {周律/LimeGreen} ");

            quest.TaskDescription.Add("与雪白县的阵地队长 {周律/LimeGreen} 交谈");

            registry.Quests.Register(quest);
        }
    }
}
