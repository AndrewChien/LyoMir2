using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/153.txt
    /// Key：Quests/153
    /// </summary>
    public sealed class Quest_153_c936ecb0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/153")
            {
                ExpReward = 3900,
            };

            quest.Description.Add("There seem's tobe a pattern to the Scyther..");
            quest.Description.Add("Maybe someone in {CastleBichon/Yellow} can scyther the");
            quest.Description.Add("ancient symbols.");

            quest.TaskDescription.Add("Return to {CastleBichon/Yellow} Enquire about the symbols.");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(533, message: "向图书馆询问"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(534, message: "到客栈询问"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(535, message: "终于明白镰刀是怎么工作的了"));
            quest.FlagTasks.Add(new QuestFlagTaskDefinition(536, message: "回到奥马洞穴的神秘石"));

            registry.Quests.Register(quest);
        }
    }
}
