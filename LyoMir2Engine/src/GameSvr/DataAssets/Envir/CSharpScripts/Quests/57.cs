using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/57.txt
    /// Key：Quests/57
    /// </summary>
    public sealed class Quest_57_5e8cc7f7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/57")
            {
                ExpReward = 2530,
                GoldReward = 3350,
            };

            quest.Description.Add("我们被怪物袭击了.现在需要{比奇城/Yellow}的支援.");
            quest.Description.Add("你能把这张回复文书送回去吗?");

            quest.TaskDescription.Add("带{回复文书/LightSteelBlue}给{Kyle/LimeGreen}.");

            quest.CarryItems.Add(new QuestItemTaskDefinition("回复文书", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
