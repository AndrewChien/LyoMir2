using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/28.txt
    /// Key：Quests/28
    /// </summary>
    public sealed class Quest_28_8611328e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/28")
            {
                ExpReward = 2500,
                GoldReward = 2500,
            };

            quest.Description.Add("你好旅行者,最近在这一带你真是远近闻名啊 ");
            quest.Description.Add("你能也帮我个忙吗?");
            quest.Description.Add("随着战事越来越紧张,最近药品的需求不断增加,");
            quest.Description.Add("但制作药品的材料却一直很短缺");
            quest.Description.Add("我们尤其需要的是{网/LightSteelBlue},");
            quest.Description.Add("这玩意在{毒蜘蛛/Crimson}身上能搞到");
            quest.Description.Add("请帮我弄来一些好吗?");

            quest.TaskDescription.Add("在{毒蜘蛛/Crimson}身上收集5个{网/LightSteelBlue}. ");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("网", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
