using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/55.txt
    /// Key：Quests/55
    /// </summary>
    public sealed class Quest_55_b99eaa60 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/55")
            {
                ExpReward = 12750,
                GoldReward = 12750,
            };

            quest.Description.Add("快帮帮我.我需要充实我的货源");
            quest.Description.Add("你能帮我找一些材料吗?");
            quest.Description.Add("它们在{比奇省/Yellow}附近山洞中的怪物手里");

            quest.TaskDescription.Add("在{天然洞穴/Yellow}收集5个 {蝙蝠牙/LightSteelBlue}和 {骷髅头/LightSteelBlue},");
            quest.TaskDescription.Add("在{废矿/Yellow}收集 {僵尸之眼/LightSteelBlue}");

            quest.CompletionDescription.Add("谢谢你,勇敢的冒险者");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("蝙蝠牙", count: 5));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("骷髅头", count: 5));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("僵尸之眼", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
