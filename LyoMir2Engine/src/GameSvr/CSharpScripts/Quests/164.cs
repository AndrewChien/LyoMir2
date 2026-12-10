using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/164.txt
    /// Key：Quests/164
    /// </summary>
    public sealed class Quest_164_ffcbf995 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/164")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("去拜访持有宝石的 {夔龙城/Yellow}  {研究团长/LimeGreen}");
            quest.Description.Add("确认珠子与碎片的关系");

            quest.TaskDescription.Add("与夔龙城的研究团长交谈");

            registry.Quests.Register(quest);
        }
    }
}
