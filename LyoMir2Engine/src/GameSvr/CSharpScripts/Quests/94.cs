using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/94.txt
    /// Key：Quests/94
    /// </summary>
    public sealed class Quest_94_df43a2b0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/94")
            {
                ExpReward = 35000,
                GoldReward = 35000,
            };

            quest.Description.Add("找到{遗失的骸骨/LimeGreen}之后发现,");
            quest.Description.Add("他已经被蜘蛛杀死了.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("天狼蜘蛛"));

            registry.Quests.Register(quest);
        }
    }
}
