using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/104.txt
    /// Key：Quests/104
    /// </summary>
    public sealed class Quest_104_a3614cac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/104")
            {
                ExpReward = 95000,
                GoldReward = 95000,
            };

            quest.Description.Add("我曾经去{死亡山谷地牢/Yellow}打猎,");
            quest.Description.Add("结果遇到了很多{钳虫/Crimson},");
            quest.Description.Add("慌乱之中我丢失了我的宝剑,");
            quest.Description.Add("请你帮我找回来。");

            quest.TaskDescription.Add("前往{死亡山谷地牢/Yellow}击杀{钳虫/Crimson}");
            quest.TaskDescription.Add("获取{龙之宝剑/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("龙之宝剑"));

            registry.Quests.Register(quest);
        }
    }
}
