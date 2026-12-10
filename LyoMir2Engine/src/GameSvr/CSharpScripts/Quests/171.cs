using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/171.txt
    /// Key：Quests/171
    /// </summary>
    public sealed class Quest_171_578667d2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/171")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("拜访 {夔龙城/Yellow} 营房外 {研究团长/LimeGreen}");
            quest.Description.Add("转交 {咒魔神秘石/LightSteelBlue}");

            quest.TaskDescription.Add("与夔龙城的研究团长交谈");

            quest.CarryItems.Add(new QuestItemTaskDefinition("咒魔神秘石"));

            registry.Quests.Register(quest);
        }
    }
}
