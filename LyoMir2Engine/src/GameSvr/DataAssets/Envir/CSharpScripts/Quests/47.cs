using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/47.txt
    /// Key：Quests/47
    /// </summary>
    public sealed class Quest_47_427ce57f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/47")
            {
                ExpReward = 7000,
                GoldReward = 7000,
            };

            quest.Description.Add("你好,旅行者,我有个小小的请求.");
            quest.Description.Add("我在{天然洞穴/Yellow}冒险时把妹妹的戒指遗失了,");
            quest.Description.Add("请帮我找回来好吗!（需要在洞蛆身上挖取）");

            quest.TaskDescription.Add("在{天然洞穴/Yellow}找到{水晶戒指/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("水晶戒指"));

            registry.Quests.Register(quest);
        }
    }
}
