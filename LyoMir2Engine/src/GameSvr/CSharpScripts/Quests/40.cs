using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/40.txt
    /// Key：Quests/40
    /// </summary>
    public sealed class Quest_40_ef41e0ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/40")
            {
                ExpReward = 5500,
                GoldReward = 5500,
            };

            quest.Description.Add("你好旅行者.我搬来{沃玛森林/Yellow}已经40年了.");
            quest.Description.Add("曾经,我努力猎杀着周围的怪物,");
            quest.Description.Add("但现在我老了,干不动了,你能帮帮我吗?");

            quest.TaskDescription.Add("为{MasterShok/LimeGreen}猎杀5只{半兽战士/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("半兽战士", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
