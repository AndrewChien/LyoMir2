using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/30.txt
    /// Key：Quests/30
    /// </summary>
    public sealed class Quest_30_0ce5bded : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/30")
            {
                ExpReward = 4000,
                GoldReward = 4000,
            };

            quest.Description.Add("你好冒险家,我在从{盟重省/Yellow}回{毒蛇山谷/Yellow}的路上");
            quest.Description.Add("遭到了{恶狼/Crimson}的袭击,慌乱之中我的背包丢了, ");
            quest.Description.Add("我最珍贵的{翡翠戒指/LightSteelBlue}还在包里");
            quest.Description.Add("你能帮我找回来吗?");

            quest.TaskDescription.Add("在{恶狼/Crimson}身上找到{翡翠戒指/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("翡翠戒指"));

            registry.Quests.Register(quest);
        }
    }
}
