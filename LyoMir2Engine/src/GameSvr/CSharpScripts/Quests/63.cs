using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/63.txt
    /// Key：Quests/63
    /// </summary>
    public sealed class Quest_63_7bd611cf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/63")
            {
                ExpReward = 9240,
                GoldReward = 11100,
            };

            quest.Description.Add("勇士,现在整个{比奇省/Yellow}都在传颂着你乐于助人的故事.");
            quest.Description.Add("请问你还有没有时间再帮我个小忙呢?");
            quest.Description.Add("很久以前,我有一个一起狩猎的朋友.");
            quest.Description.Add("有一天我们前往{废矿/Yellow}狩猎时遇到了危险.");
            quest.Description.Add("我们试图逃脱,但是遇到了太多的僵尸.");
            quest.Description.Add("我朋友决定隐藏起来,由我出来寻求帮助.");
            quest.Description.Add("我出来后向人们寻求帮助,但是一无所获.");
            quest.Description.Add("现在我的朋友很可能已经凶多吉少,但我仍想试试,");
            quest.Description.Add("请你帮我找到他,他身上经常戴着一个项链.");

            quest.TaskDescription.Add("试着寻找{Vincent的/LimeGreen}朋友");
            quest.TaskDescription.Add("最后一次见到他是在{矿区通道二/Yellow}的100,100附近.");
            quest.TaskDescription.Add("矿区通道二可以从入口走右手边前往废矿东部");
            quest.TaskDescription.Add("再从废矿东部经过矿区一层到达.");

            registry.Quests.Register(quest);
        }
    }
}
