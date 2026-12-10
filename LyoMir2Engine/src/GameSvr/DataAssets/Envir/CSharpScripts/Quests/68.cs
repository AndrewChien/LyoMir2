using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/68.txt
    /// Key：Quests/68
    /// </summary>
    public sealed class Quest_68_7e59b38a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/68")
            {
                ExpReward = 30000,
                GoldReward = 19000,
            };

            quest.Description.Add("你好旅行者,我还有一个小请求,");
            quest.Description.Add("我把我最喜欢的项链丢在{昆虫洞/Yellow}了.");
            quest.Description.Add("你能帮我找找吗?");

            quest.TaskDescription.Add("杀掉{血蛙/Crimson}并收集{蓝翡翠吊坠/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("蓝翡翠吊坠"));

            registry.Quests.Register(quest);
        }
    }
}
