using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/4.txt
    /// Key：Quests/4
    /// </summary>
    public sealed class Quest_4_5d86fc87 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/4")
            {
                ExpReward = 400,
                GoldReward = 2500,
            };

            quest.Description.Add("啊,你就是 {允熙/LimeGreen} 提到的冒险家");
            quest.Description.Add("你能帮我猎几头 {鹿/Crimson} 并带回一些 {鹿肉/LightSteelBlue} 吗?");
            quest.Description.Add("如果你想了解更多关于屠夫的帮助,请按\"H\"键");

            quest.TaskDescription.Add("猎杀 {鹿/Crimson} 并收集5块 {鹿肉/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("鹿肉", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("古铜戒指"));

            registry.Quests.Register(quest);
        }
    }
}
