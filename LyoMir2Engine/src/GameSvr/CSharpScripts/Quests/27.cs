using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/27.txt
    /// Key：Quests/27
    /// </summary>
    public sealed class Quest_27_ac4223e5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/27")
            {
                ExpReward = 5520,
                GoldReward = 6000,
            };

            quest.Description.Add("你来的正好.");
            quest.Description.Add("{MongchonEdwin/LimeGreen}刚才走的时候给你留了个口信儿");
            quest.Description.Add("请去{客栈/Yellow}找他吧,客栈就在比奇城的南城");

            quest.TaskDescription.Add("去和{客栈/Yellow}的{MongchonEdwin/LimeGreen}谈谈");

            registry.Quests.Register(quest);
        }
    }
}
