using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/162.txt
    /// Key：Quests/162
    /// </summary>
    public sealed class Quest_162_6760904d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/162")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("将光辉团长的指令转达给 {盟重省/Yellow} 的光辉团 {研究员/LimeGreen}");

            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            registry.Quests.Register(quest);
        }
    }
}
