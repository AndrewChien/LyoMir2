using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/176.txt
    /// Key：Quests/176
    /// </summary>
    public sealed class Quest_176_1c6ae9c4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/176")
            {
                ExpReward = 333000000,
            };

            quest.Description.Add("你好旅行者,欢迎来到 {夔龙城/Yellow}");
            quest.Description.Add("替我拜访夔龙城西侧的警戒团长");

            quest.TaskDescription.Add("与警戒团长 {婴穗/LimeGreen}交谈,");
            quest.TaskDescription.Add("他就在{夔龙城/Yellow} 50:215 附近");

            registry.Quests.Register(quest);
        }
    }
}
