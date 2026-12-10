using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/61.txt
    /// Key：Quests/61
    /// </summary>
    public sealed class Quest_61_2019ec91 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/61")
            {
                ExpReward = 6160,
                GoldReward = 7400,
            };

            quest.Description.Add("我听说{沃玛森林/Yellow}那边需要一些帮助.");
            quest.Description.Add("希望你能前往{沃玛森林/Yellow}帮助他们处理{昆虫洞/Yellow}的麻烦.");

            quest.TaskDescription.Add("请与{MasterShok/LimeGreen}交谈,他在{沃玛森林/Yellow}.");

            registry.Quests.Register(quest);
        }
    }
}
