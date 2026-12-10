using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/166.txt
    /// Key：Quests/166
    /// </summary>
    public sealed class Quest_166_2bbce4c1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/166")
            {
                ExpReward = 260000000,
            };

            quest.Description.Add("去调查盟重省 {沙遗迹 /Yellow} 的怪物 {咒魔剑士/Crimson}");
            quest.Description.Add("收集17把 {咒魔剑士的剑/LightSteelBlue} ");

            quest.TaskDescription.Add("收集 {咒魔剑士的剑/LightSteelBlue} 交给盟重省光辉团研究员");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("咒魔剑士的剑", count: 17));

            registry.Quests.Register(quest);
        }
    }
}
