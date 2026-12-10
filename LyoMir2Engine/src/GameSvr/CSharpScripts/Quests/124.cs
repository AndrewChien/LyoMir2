using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/124.txt
    /// Key：Quests/124
    /// </summary>
    public sealed class Quest_124_c8294338 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/124")
            {
                ExpReward = 385000,
                GoldReward = 185000,
            };

            quest.Description.Add("我需要你的帮助.");
            quest.Description.Add("你能前往洞窟帮我收集一些{雪白的骷髅/LightSteelBlue}吗?");

            quest.TaskDescription.Add("猎杀{骷髅弓箭手/Crimson},{骷髅刀斧手/Crimson}和{骷髅长枪兵/Crimson}");
            quest.TaskDescription.Add("并收集10个{雪白的骷髅/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("雪白的骷髅", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
