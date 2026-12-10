using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/43.txt
    /// Key：Quests/43
    /// </summary>
    public sealed class Quest_43_bbe96f54 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/43")
            {
                ExpReward = 3360,
                GoldReward = 4625,
            };

            quest.Description.Add("你知道{毒蛇山谷/Yellow}在哪吗?");
            quest.Description.Add("这个小村子在我们的西北方.");
            quest.Description.Add("{Robert/LimeGreen}正在寻求一些帮助.");
            quest.Description.Add("你有兴趣去一趟吗?");

            quest.TaskDescription.Add("与{Robert/LimeGreen}交谈,他就在{毒蛇山谷/Yellow}");

            registry.Quests.Register(quest);
        }
    }
}
