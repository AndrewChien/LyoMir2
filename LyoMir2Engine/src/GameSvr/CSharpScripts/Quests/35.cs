using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/35.txt
    /// Key：Quests/35
    /// </summary>
    public sealed class Quest_35_3924fc57 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/35")
            {
                ExpReward = 2055,
                GoldReward = 3000,
            };

            quest.Description.Add("你听说过{蛇酒/LightSteelBlue}吗?");
            quest.Description.Add("这种酒是用{红蛇/Crimson}酿成的.");
            quest.Description.Add("我曾经在{毒蛇山谷/Yellow}买到过一次,");
            quest.Description.Add("至今回味无穷啊");

            quest.TaskDescription.Add("请从{Robert/LimeGreen}手里购买{蛇酒/LightSteelBlue}");

            registry.Quests.Register(quest);
        }
    }
}
