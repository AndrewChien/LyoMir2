using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/83.txt
    /// Key：Quests/83
    /// </summary>
    public sealed class Quest_83_babe3b55 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/83")
            {
                ExpReward = 12690,
                GoldReward = 22125,
            };

            quest.Description.Add("很高兴再见到你旅行者.");
            quest.Description.Add("你能帮我把这批布料订单送给{道馆/Yellow}的{Sam/LimeGreen}吗.");

            quest.TaskDescription.Add("前往{沃玛森林/Yellow}北方的道馆");
            quest.TaskDescription.Add("把{见习套装/LightSteelBlue}带给{DraperySam/LimeGreen}.");

            quest.CarryItems.Add(new QuestItemTaskDefinition("见习套装", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
