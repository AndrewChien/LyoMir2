using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/169.txt
    /// Key：Quests/169
    /// </summary>
    public sealed class Quest_169_d52e88a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/169")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("拜访 {盟重省/Yellow} 光辉团 {研究员/LimeGreen}");
            quest.Description.Add("再次调查沙遗迹内部");

            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            registry.Quests.Register(quest);
        }
    }
}
