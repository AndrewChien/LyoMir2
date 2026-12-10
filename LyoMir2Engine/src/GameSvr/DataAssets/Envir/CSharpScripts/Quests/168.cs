using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/168.txt
    /// Key：Quests/168
    /// </summary>
    public sealed class Quest_168_d704ca71 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/168")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("拜访 {夔龙城/Yellow} 营房外的 {研究团长/LimeGreen}");
            quest.Description.Add("将咒魔术士的 {咒魔术士的杖、异常咒魔珠/LightSteelBlue} ");
            quest.Description.Add("之间的法力增幅原理告诉他");

            quest.TaskDescription.Add("与夔龙城的研究团长交谈");

            registry.Quests.Register(quest);
        }
    }
}
