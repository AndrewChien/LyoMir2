using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/89.txt
    /// Key：Quests/89
    /// </summary>
    public sealed class Quest_89_07210f5d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/89")
            {
                ExpReward = 33000,
                GoldReward = 33000,
            };

            quest.Description.Add("我听说西面的{道馆矿区/Yellow}中有很多僵尸出没,");
            quest.Description.Add("去帮我杀掉他们.");

            quest.TaskDescription.Add("消灭{被诅咒的萨满/Crimson},{被诅咒的僵尸/Crimson},");
            quest.TaskDescription.Add("{被诅咒的神父/Crimson}各5只.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("被诅咒的萨满", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("被诅咒的僵尸", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("被诅咒的神父", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
