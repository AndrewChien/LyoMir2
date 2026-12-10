using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/69.txt
    /// Key：Quests/69
    /// </summary>
    public sealed class Quest_69_aa3052a8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/69")
            {
                ExpReward = 9855,
                GoldReward = 14250,
            };

            quest.Description.Add("我朋友前往{昆虫洞/Yellow}去找草药已经几天了,");
            quest.Description.Add("但是直到现在还没回来.");
            quest.Description.Add("你能去{昆虫洞/Yellow}找找{Soho/LimeGreen}吗?");

            quest.TaskDescription.Add("寻找{Soho/LimeGreen},他可能在{昆虫洞/Yellow}二层114:155附近.");

            registry.Quests.Register(quest);
        }
    }
}
