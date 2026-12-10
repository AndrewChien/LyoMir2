using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/127.txt
    /// Key：Quests/127
    /// </summary>
    public sealed class Quest_127_296a3807 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/127")
            {
                ExpReward = 460000,
                GoldReward = 200000,
            };

            quest.Description.Add("{潘夜岛/Yellow}的{VillageChief/LimeGreen}需要{潘夜史书/LightSteelBlue}?");
            quest.Description.Add("很抱歉,之前我被怪物袭击,");
            quest.Description.Add("很多东西都遗失了,包括那本书.");
            quest.Description.Add("对了,袭击我的怪物是{邪恶巨人王/Crimson}.");

            quest.TaskDescription.Add("杀掉{邪恶巨人王/Crimson}并取得{潘夜史书/LightSteelBlue},这只怪物");
            quest.TaskDescription.Add("一般在赤月峡谷一层二的251:272附近游荡");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("潘夜史书"));

            registry.Quests.Register(quest);
        }
    }
}
