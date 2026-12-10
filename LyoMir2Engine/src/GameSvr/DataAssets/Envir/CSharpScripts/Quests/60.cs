using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/60.txt
    /// Key：Quests/60
    /// </summary>
    public sealed class Quest_60_d6ef2d95 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/60")
            {
                ExpReward = 15000,
                GoldReward = 15000,
            };

            quest.Description.Add("这是个{比奇省/Yellow}附近的小农场.现在它被昆虫袭击了.");
            quest.Description.Add("这份报告说那些昆虫生活在{昆虫洞/Yellow}.");
            quest.Description.Add("你能去{昆虫洞/Yellow}清理一下吗?");

            quest.TaskDescription.Add("在{沃玛森林/Yellow}里找到昆虫洞");
            quest.TaskDescription.Add("在里面猎杀5只{血蛙/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("血蛙", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
