using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/79.txt
    /// Key：Quests/79
    /// </summary>
    public sealed class Quest_79_e7dc7366 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/79")
            {
                ExpReward = 20000,
                GoldReward = 30000,
            };

            quest.Description.Add("{蛇谷矿区/Yellow}洞穴深处散发出阴冷邪恶的气息,");
            quest.Description.Add("你能帮我去调查一下吗?");

            quest.TaskDescription.Add("调查{蛇谷矿区/Yellow}中邪恶的来源,");
            quest.TaskDescription.Add("在矿区2层220:89附近似乎有些异常.");

            registry.Quests.Register(quest);
        }
    }
}
