using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/138.txt
    /// Key：Quests/138
    /// </summary>
    public sealed class Quest_138_be190297 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/138")
            {
                ExpReward = 105000,
                GoldReward = 60000,
            };

            quest.Description.Add("Recently we have discovered a new area called ");
            quest.Description.Add("{AncientRuins/Yellow}.  However,the olny way ");
            quest.Description.Add("to go there is by going through EvilHeart. ");
            quest.Description.Add("As you can see, I cant't go throught EvilHeart ");
            quest.Description.Add("due to all the monsters in there. Therefore, ");
            quest.Description.Add("I'm here trying to create a force that will ");
            quest.Description.Add("defeat the monsters. So.. will you be able to help me ");
            quest.Description.Add("out by killing the monsters inside of {RedCave/Yellow}? ");
            quest.Description.Add("If are less monsters then the force will be able to ");
            quest.Description.Add("complete their task more easily.");

            quest.TaskDescription.Add("Eliminate 12 {GhastlyLeecher/Crimson}, {CyanoGhast/Crimson}, ");
            quest.TaskDescription.Add("{MutatedManworm/Crimson} and {CrazyManworm/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("GhastlyLeecher", count: 12));
            quest.KillTasks.Add(new QuestKillTaskDefinition("CyanoGhast", count: 12));
            quest.KillTasks.Add(new QuestKillTaskDefinition("MutatedManworm", count: 12));
            quest.KillTasks.Add(new QuestKillTaskDefinition("CrazyManworm", count: 12));

            registry.Quests.Register(quest);
        }
    }
}
