using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/134.txt
    /// Key：Quests/134
    /// </summary>
    public sealed class Quest_134_ecb2604f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/134")
            {
                ExpReward = 840700,
                GoldReward = 120000,
            };

            quest.Description.Add("请把这个{海藻药/LightSteelBlue}送到{梦村土城/Yellow}.");

            quest.TaskDescription.Add("将{海藻药/LightSteelBlue}带给梦村土城的{工艺夫人/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("海藻药", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
