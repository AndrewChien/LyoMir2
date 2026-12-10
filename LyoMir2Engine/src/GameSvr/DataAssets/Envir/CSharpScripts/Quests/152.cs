using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/152.txt
    /// Key：Quests/152
    /// </summary>
    public sealed class Quest_152_e9645340 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/152")
            {
                ExpReward = 3500,
            };

            quest.Description.Add("一块神秘的石头......带有未知的古代符文");
            quest.Description.Add("你一定有办法解开这些符文");

            quest.TaskDescription.Add("Search {OmaCavern/Yellow} for the {AncientScyther/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("AncientScyther"));

            registry.Quests.Register(quest);
        }
    }
}
