using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/143.txt
    /// Key：Quests/143
    /// </summary>
    public sealed class Quest_143_49fff4bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/143")
            {
            };

            quest.Description.Add("传说在很久很久以前,");
            quest.Description.Add("某个恶人偷走我们学校的圣剑,传说中一旦风暴来袭");
            quest.Description.Add("且恶龙出现之时,圣剑将会破碎并释放出它强大");
            quest.Description.Add("的力量玛法大陆还流传着一首古老的歌谣,");
            quest.Description.Add("{\"风暴现,恶龙出,圣剑碎,天地崩\"/Yellow}");
            quest.Description.Add("当然,这可能只是一个传说而已");
            quest.Description.Add("但如果圣剑真的存在且又如此强大,");
            quest.Description.Add("那么它失去了道馆的控制将是非常可怕的");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(527, message: "与道馆教头交谈"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(528, message: "与道馆馆长天尊交谈"));

            registry.Quests.Register(quest);
        }
    }
}
