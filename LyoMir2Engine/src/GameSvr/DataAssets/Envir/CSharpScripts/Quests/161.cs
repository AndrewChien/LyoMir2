using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/161.txt
    /// Key：Quests/161
    /// </summary>
    public sealed class Quest_161_1262ea31 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/161")
            {
                ExpReward = 150000000,
            };

            quest.Description.Add("去 {沙遗迹 /Yellow} 调查杀厉鬼、太古鼠、大蟒的增长情况");
            quest.Description.Add("并向夔龙城光辉团长报告");

            quest.TaskDescription.Add("消灭");
            quest.TaskDescription.Add("25只 {杀厉鬼/Crimson} ");
            quest.TaskDescription.Add("25只 {太古鼠/Crimson}");
            quest.TaskDescription.Add("25只 {大蟒/Crimson} ");

            quest.KillTasks.Add(new QuestKillTaskDefinition("杀厉鬼", count: 25));
            quest.KillTasks.Add(new QuestKillTaskDefinition("太古鼠", count: 25));
            quest.KillTasks.Add(new QuestKillTaskDefinition("大蟒", count: 25));

            registry.Quests.Register(quest);
        }
    }
}
