using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/163.txt
    /// Key：Quests/163
    /// </summary>
    public sealed class Quest_163_180477e5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/163")
            {
                ExpReward = 200000000,
            };

            quest.Description.Add("为研究 {沙遗迹 /Yellow} 怪物使用的特殊力量");
            quest.Description.Add("狩猎  {咒魔火弓师、咒魔风弓师/Crimson} ");
            quest.Description.Add("收集弓师的 {咒魔珠/LightSteelBlue} 15个");

            quest.TaskDescription.Add("狩猎 {咒魔火弓师、咒魔风弓师/Crimson} 收集 {咒魔珠/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("咒魔珠", count: 15));

            registry.Quests.Register(quest);
        }
    }
}
