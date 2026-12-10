using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/37.txt
    /// Key：Quests/37
    /// </summary>
    public sealed class Quest_37_ea4e42e9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/37")
            {
                ExpReward = 4110,
                GoldReward = 1500,
            };

            quest.Description.Add("这是酿好的{蛇酒/LightSteelBlue}.");
            quest.Description.Add("请再辛苦一趟,把它带给{MongchonScout/LimeGreen}吧!");

            quest.TaskDescription.Add("带{蛇酒/LightSteelBlue}给{MongchonScout/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("蛇酒", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
