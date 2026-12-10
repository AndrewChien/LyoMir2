using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/102.txt
    /// Key：Quests/102
    /// </summary>
    public sealed class Quest_102_dab722de : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/102")
            {
                ExpReward = 25340,
                GoldReward = 47500,
            };

            quest.Description.Add("哦,你好旅行者");
            quest.Description.Add("不知道你有没有去过 {梦村土城/Yellow}");
            quest.Description.Add("他们现在需要一些帮助");

            quest.TaskDescription.Add("与 {梦村土城/Yellow} 的 {甄叔/LimeGreen} 交谈");

            registry.Quests.Register(quest);
        }
    }
}
