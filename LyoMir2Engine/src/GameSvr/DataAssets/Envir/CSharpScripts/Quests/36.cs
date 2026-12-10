using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/36.txt
    /// Key：Quests/36
    /// </summary>
    public sealed class Quest_36_54f3219b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/36")
            {
                ExpReward = 4000,
                GoldReward = 4000,
            };

            quest.Description.Add("我很抱歉,{蛇酒/LightSteelBlue}卖光了");
            quest.Description.Add("我可以帮你酿一些,但是你得给我材料才行");

            quest.TaskDescription.Add("从蛇身上收集5个{蛇躯/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("蛇躯", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
