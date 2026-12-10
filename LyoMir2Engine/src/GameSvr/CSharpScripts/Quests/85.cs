using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/85.txt
    /// Key：Quests/85
    /// </summary>
    public sealed class Quest_85_c8d308b7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/85")
            {
                ExpReward = 35000,
                GoldReward = 35000,
            };

            quest.Description.Add("Myths和Rumours说需要收集一些{僵尸之心/LightSteelBlue}.");
            quest.Description.Add("这对消灭它们很有帮助.");

            quest.TaskDescription.Add("从{被诅咒的神父/Crimson}身上收集5个{僵尸之心/LightSteelBlue}.");
            quest.TaskDescription.Add("他们就盘踞在{道馆矿区/Yellow}内.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("僵尸之心", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
