using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/56.txt
    /// Key：Quests/56
    /// </summary>
    public sealed class Quest_56_0206eef8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/56")
            {
                ExpReward = 12500,
                GoldReward = 12500,
            };

            quest.Description.Add("你尝过 {蝙蝠翅膀/LightSteelBlue} 吗?");
            quest.Description.Add("它的味道很棒.我以前曾经是以卖这个为生的,");
            quest.Description.Add("你能帮我再去找些来吗?");

            quest.TaskDescription.Add("收集5个 {蝙蝠翅膀/LightSteelBlue} 然后向 {店员/LimeGreen} 复命");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("蝙蝠翅膀", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
