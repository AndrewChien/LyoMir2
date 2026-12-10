using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/120.txt
    /// Key：Quests/120
    /// </summary>
    public sealed class Quest_120_838ea975 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/120")
            {
                ExpReward = 385000,
                GoldReward = 185000,
            };

            quest.Description.Add("我的老师希望我收集一些草药,");
            quest.Description.Add("但是它们只能在{恶灵僵尸/Crimson}身上找到,");
            quest.Description.Add("他们太厉害,我基本无法靠近它们.");
            quest.Description.Add("你能去帮我弄点{尸灵花/LightSteelBlue}吗?");

            quest.TaskDescription.Add("前往潘夜岛,猎杀{恶灵僵尸/Crimson}");
            quest.TaskDescription.Add("收集5个{尸灵花/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("尸灵花", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
