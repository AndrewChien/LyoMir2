using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/137.txt
    /// Key：Quests/137
    /// </summary>
    public sealed class Quest_137_7dde1b61 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/137")
            {
                ExpReward = 3885000,
                GoldReward = 3885000,
            };

            quest.Description.Add("你已经去过{远古石墓/Yellow}了吗?");
            quest.Description.Add("能帮我再去收集12瓶{血之药/LightSteelBlue}吗?");
            quest.Description.Add("据说远古蝎蛇身上可以采集到这种药.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("血之药", count: 12));

            registry.Quests.Register(quest);
        }
    }
}
