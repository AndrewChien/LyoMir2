using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/173.txt
    /// Key：Quests/173
    /// </summary>
    public sealed class Quest_173_c835edd3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/173")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("前往本国出发前，接受的最终考验吧！");
            quest.Description.Add("拜访 {沙遗迹/Yellow} 的光辉团部长 {郭圭/LimeGreen}");

            quest.TaskDescription.Add("与沙遗迹的光辉团部长交谈");

            registry.Quests.Register(quest);
        }
    }
}
