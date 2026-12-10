using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/58.txt
    /// Key：Quests/58
    /// </summary>
    public sealed class Quest_58_29c1421c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/58")
            {
                ExpReward = 12500,
                GoldReward = 12500,
            };

            quest.Description.Add("嗯..这次攻势似乎是由{骷髅精灵/Crimson}发起的.");
            quest.Description.Add("我们现在为了布防,暂时分不出人手去对付它,");
            quest.Description.Add("你能帮我杀掉骷髅精灵吗?");
            quest.Description.Add("（骷髅精灵一般盘踞在兽人古墓中）");

            quest.TaskDescription.Add("猎杀{骷髅精灵/Crimson}并把它的{头骨/LightSteelBlue}带回来");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("骷髅头骨"));

            registry.Quests.Register(quest);
        }
    }
}
