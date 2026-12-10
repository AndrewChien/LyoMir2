using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/146.txt
    /// Key：Quests/146
    /// </summary>
    public sealed class Quest_146_3819f277 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/146")
            {
            };

            quest.Description.Add("穿过{丛林迷宫/Yellow}进入{RedValley/Yellow}");

            quest.TaskDescription.Add("击杀{血巨人/Crimson}并取得{翡翠晶/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("翡翠晶"));

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(530, message: "Travel to RedValley_5F and Take the 翡翠晶 to BigTaoist"));

            registry.Quests.Register(quest);
        }
    }
}
