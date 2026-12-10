using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/98.txt
    /// Key：Quests/98
    /// </summary>
    public sealed class Quest_98_ba734bb0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/98")
            {
                ExpReward = 41000,
                GoldReward = 41000,
            };

            quest.Description.Add("我们需要尽快化解这场危机.");
            quest.Description.Add("请前往西南方向的{沃玛寺庙/Yellow}杀掉他们.");

            quest.TaskDescription.Add("猎杀10只{粪虫/Crimson}和{沃玛战士/Crimson}");

            quest.CompletionDescription.Add("很好,你是化解这场危机的希望.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("粪虫", count: 10));
            quest.KillTasks.Add(new QuestKillTaskDefinition("沃玛战士", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
