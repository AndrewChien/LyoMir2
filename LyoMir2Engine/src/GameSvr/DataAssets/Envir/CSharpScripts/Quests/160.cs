using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/160.txt
    /// Key：Quests/160
    /// </summary>
    public sealed class Quest_160_946a6b60 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/160")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("为了调查盟重省 {沙遗迹/Yellow} 的异常气息");
            quest.Description.Add("前往 {盟重省/Yellow} 寻找 {光辉团研究员/LimeGreen}");

            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            registry.Quests.Register(quest);
        }
    }
}
