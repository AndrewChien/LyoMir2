using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/42.txt
    /// Key：Quests/42
    /// </summary>
    public sealed class Quest_42_838de5ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/42")
            {
                ExpReward = 6000,
                GoldReward = 1500,
            };

            quest.Description.Add("你好旅行者,我最近正在计划前往{盟重省/Yellow},");
            quest.Description.Add("但是我听说路上不是很太平,");
            quest.Description.Add("你能帮我杀一些蛇吗?");

            quest.TaskDescription.Add("消灭5{赤色毒蛇/Crimson}和{斑纹虎蛇/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("赤色毒蛇", count: 5));
            quest.KillTasks.Add(new QuestKillTaskDefinition("斑纹虎蛇", count: 5));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("SolidBronzeAxe"));

            registry.Quests.Register(quest);
        }
    }
}
