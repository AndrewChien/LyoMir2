using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/172.txt
    /// Key：Quests/172
    /// </summary>
    public sealed class Quest_172_760011d9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/172")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("我将尽力将 {咒魔神秘石/LightSteelBlue} 的咒魔解除");
            quest.Description.Add("你可以去 {夔龙城/Yellow} 找 {光辉团长/LimeGreen} 报告");

            quest.TaskDescription.Add("与夔龙城的光辉团长交谈");

            registry.Quests.Register(quest);
        }
    }
}
