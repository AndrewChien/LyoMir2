using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/97.txt
    /// Key：Quests/97
    /// </summary>
    public sealed class Quest_97_7a3543fb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/97")
            {
                ExpReward = 6900,
                GoldReward = 12815,
            };

            quest.Description.Add("旅行者,请前往{沃玛村/Yellow}鼓舞{SubjugationLead/LimeGreen}的士气.");

            quest.TaskDescription.Add("前往{沃玛村/Yellow}鼓舞他们面对即将到来的危险.");

            registry.Quests.Register(quest);
        }
    }
}
