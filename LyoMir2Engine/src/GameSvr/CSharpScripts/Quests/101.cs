using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/101.txt
    /// Key：Quests/101
    /// </summary>
    public sealed class Quest_101_0b60faa3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/101")
            {
                ExpReward = 82000,
                GoldReward = 20500,
            };

            quest.Description.Add("咆哮...不断的咆哮...");
            quest.Description.Add("找到恶魔的藏身之处并杀掉它");

            quest.TaskDescription.Add("猎杀{半兽勇士/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("半兽勇士"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("黑铁之靴"));

            registry.Quests.Register(quest);
        }
    }
}
