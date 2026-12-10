using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/82.txt
    /// Key：Quests/82
    /// </summary>
    public sealed class Quest_82_b3b2545e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/82")
            {
                ExpReward = 29500,
                GoldReward = 29500,
            };

            quest.Description.Add("旅行者...旅行者...我现在急需你的帮助...");
            quest.Description.Add("我刚刚在{蛇谷矿区/Yellow}中");
            quest.Description.Add("发现了一种极其稀有的{白蛇/Crimson}.");
            quest.Description.Add("你能帮我杀掉它吗");

            quest.TaskDescription.Add("猎杀{蛇谷矿区二层/Yellow}220:360附近的{白蛇/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("白蛇"));

            registry.Quests.Register(quest);
        }
    }
}
