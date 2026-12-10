using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/109.txt
    /// Key：Quests/109
    /// </summary>
    public sealed class Quest_109_03fe729a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/109")
            {
                ExpReward = 100000,
                GoldReward = 100000,
            };

            quest.Description.Add("你好旅行者,我在寻找另外的{比奇令牌1/LightSteelBlue}");
            quest.Description.Add("和{比奇令牌2/LightSteelBlue}.");

            quest.TaskDescription.Add("请回到{隐藏入口/Yellow}寻找{比奇令牌1/LightSteelBlue}和{比奇令牌2/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("比奇令牌(1)"));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("比奇令牌(2)"));

            registry.Quests.Register(quest);
        }
    }
}
