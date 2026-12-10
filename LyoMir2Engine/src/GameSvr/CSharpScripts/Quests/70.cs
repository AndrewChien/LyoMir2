using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/70.txt
    /// Key：Quests/70
    /// </summary>
    public sealed class Quest_70_2c581e99 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/70")
            {
                ExpReward = 30000,
                GoldReward = 19000,
            };

            quest.Description.Add("几天前我被袭击了,袭击我的虫子还有毒.");
            quest.Description.Add("还好我买了{解毒剂/LightSteelBlue}可惜被怪物抢走了");

            quest.TaskDescription.Add("杀死{虎虫/Crimson}找到{Soho/LimeGreen}的{解毒剂/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("解毒剂"));

            registry.Quests.Register(quest);
        }
    }
}
