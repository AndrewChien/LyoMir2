using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/59.txt
    /// Key：Quests/59
    /// </summary>
    public sealed class Quest_59_d7b46c2d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/59")
            {
                ExpReward = 15000,
                GoldReward = 15000,
            };

            quest.Description.Add("我正在以{稀有铜矿/LightSteelBlue}为材料制作一个特殊的盔甲.");
            quest.Description.Add("你能帮我从{僵尸/Crimson}身上找到一些材料吗?");
            quest.Description.Add("它们就盘踞在{废矿/Yellow}中.");

            quest.TaskDescription.Add("猎杀{僵尸/Crimson}找到5块{稀有铜矿/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("稀有铜矿", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
