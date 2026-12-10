using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/19.txt
    /// Key：Quests/19
    /// </summary>
    public sealed class Quest_19_938695f2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/19")
            {
                ExpReward = 240,
                GoldReward = 300,
            };

            quest.Description.Add("你好,冒险家.");
            quest.Description.Add("你一定听说了最近在保护这一带的安全");
            quest.Description.Add("的“弓箭手队长”了吧?");
            quest.Description.Add("有传言说他为了支援战争正在招收门徒.");

            quest.TaskDescription.Add("与坐标320:476附近的{HighTaoist/LimeGreen}交谈.");

            registry.Quests.Register(quest);
        }
    }
}
