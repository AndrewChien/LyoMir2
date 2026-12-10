using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/54.txt
    /// Key：Quests/54
    /// </summary>
    public sealed class Quest_54_76cba312 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/54")
            {
                ExpReward = 13500,
                GoldReward = 3375,
            };

            quest.Description.Add("我需要一些打造武器的材料,");
            quest.Description.Add("{废矿/Yellow}里就有这种材料,");
            quest.Description.Add("但是那里被{僵尸/Crimson}占领了.");

            quest.TaskDescription.Add("前往{废矿/Yellow}猎杀{僵尸/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("蹒跚僵尸", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("钻地僵尸", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("爬行僵尸", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("石肤僵尸", count: 2));
            quest.KillTasks.Add(new QuestKillTaskDefinition("萨满僵尸", count: 2));

            quest.SelectRewards.Add(new QuestItemRewardDefinition("恶魔项链"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("琥珀吊坠"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("凤凰珍珠"));

            registry.Quests.Register(quest);
        }
    }
}
