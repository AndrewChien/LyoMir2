using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/66.txt
    /// Key：Quests/66
    /// </summary>
    public sealed class Quest_66_f0f1a0a9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/66")
            {
                ExpReward = 30000,
                GoldReward = 19000,
            };

            quest.Description.Add("我现在已经看不清东西了.随着年龄的增长我的视力越来越差.");
            quest.Description.Add("我听说如果吃一些虫眼视力就会变好.");
            quest.Description.Add("你能帮我带一些{虫眼/LightSteelBlue}吗?");
            quest.Description.Add("据说{魔眼/Crimson}和{碧蓝魔眼/Crimson}的虫眼治疗效果最棒了.");

            quest.TaskDescription.Add("杀掉{魔眼/Crimson}和{碧蓝魔眼/Crimson}");
            quest.TaskDescription.Add("收集5个{虫眼/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("虫眼", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
