using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/148.txt
    /// Key：Quests/148
    /// </summary>
    public sealed class Quest_148_3aa16596 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/148")
            {
            };

            quest.Description.Add("把{恶魔碎片/LightSteelBlue}交给我.");
            quest.Description.Add("这是一把不祥的恶魔之剑,");
            quest.Description.Add("你一定要在恶人获得它之前得到它!");

            quest.TaskDescription.Add("通过猎杀{赤月恶魔/Crimson}获得{恶魔碎片/LightSteelBlue}");
            quest.TaskDescription.Add("在11:27附近的角落里,你将穿过隐藏的门");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("恶魔碎片"));

            registry.Quests.Register(quest);
        }
    }
}
