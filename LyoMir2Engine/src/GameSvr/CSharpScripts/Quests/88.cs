using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/88.txt
    /// Key：Quests/88
    /// </summary>
    public sealed class Quest_88_1b345082 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/88")
            {
                ExpReward = 96500,
                GoldReward = 17500,
            };

            quest.Description.Add("这批货物被袭击了,回到道馆去报告吧.");

            quest.TaskDescription.Add("向{LeadTrainer/LimeGreen}回复.");

            registry.Quests.Register(quest);
        }
    }
}
