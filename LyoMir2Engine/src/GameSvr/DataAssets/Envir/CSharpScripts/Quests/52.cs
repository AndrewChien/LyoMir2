using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/52.txt
    /// Key：Quests/52
    /// </summary>
    public sealed class Quest_52_3aaf7d1e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/52")
            {
                ExpReward = 2000,
                GoldReward = 2000,
            };

            quest.Description.Add("你想让我帮你做{食人花茶/LightSteelBlue}?嗯..");
            quest.Description.Add("我需要一些原料.");
            quest.Description.Add("你能帮我找到1个{食人花树叶/LightSteelBlue}和1个{食人花果实/LightSteelBlue}吗?");

            quest.TaskDescription.Add("从{食人花/Crimson}身上收集{食人花树叶/LightSteelBlue}和{食人花果实/LightSteelBlue}各1个");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("食人花树叶"));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("食人花果实"));

            registry.Quests.Register(quest);
        }
    }
}
