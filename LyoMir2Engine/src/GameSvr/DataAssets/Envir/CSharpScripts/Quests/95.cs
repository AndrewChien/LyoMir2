using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/95.txt
    /// Key：Quests/95
    /// </summary>
    public sealed class Quest_95_904d9068 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/95")
            {
                ExpReward = 9650,
                GoldReward = 20500,
            };

            quest.Description.Add("我很想我的父母,你能帮帮我吗?");

            quest.TaskDescription.Add("带 {邀请函/LightSteelBlue} 给 {莫古/LimeGreen}");
            quest.TaskDescription.Add("他就住在 {比奇城/Yellow} 的酒馆内");

            quest.CarryItems.Add(new QuestItemTaskDefinition("邀请函", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
