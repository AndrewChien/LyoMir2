using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/106.txt
    /// Key：Quests/106
    /// </summary>
    public sealed class Quest_106_d22b6418 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/106")
            {
                ExpReward = 80000,
                GoldReward = 80000,
            };

            quest.Description.Add("这项链是我的{生命之石/LightSteelBlue}.");
            quest.Description.Add("这也是我返回这里的原因.请帮帮我好吗!");

            quest.TaskDescription.Add("猎杀{巨型蠕虫/Crimson}然后找回{老旧的项链/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("老旧的项链"));

            registry.Quests.Register(quest);
        }
    }
}
