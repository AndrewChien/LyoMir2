using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/45.txt
    /// Key：Quests/45
    /// </summary>
    public sealed class Quest_45_d401abe6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/45")
            {
                ExpReward = 6000,
                GoldReward = 1500,
            };

            quest.Description.Add("{红蛇/Crimson}咬伤?");
            quest.Description.Add("请转告{Robert/LimeGreen}那些{红蛇/Crimson}的毒牙可以辅助治疗.");
            quest.Description.Add("现在时间紧急,你快去杀一些{红蛇/Crimson}收集点毒牙.");

            quest.TaskDescription.Add("收集{红蛇牙/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("红蛇牙"));

            quest.FixedRewards.Add(new QuestItemRewardDefinition("BoxofHolyWater(3)"));

            registry.Quests.Register(quest);
        }
    }
}
