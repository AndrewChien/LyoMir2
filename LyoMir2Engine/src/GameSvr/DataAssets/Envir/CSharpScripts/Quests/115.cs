using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/115.txt
    /// Key：Quests/115
    /// </summary>
    public sealed class Quest_115_6b1bcccf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/115")
            {
                ExpReward = 130000,
                GoldReward = 130000,
            };

            quest.Description.Add("在{石墓/Yellow}深处,");
            quest.Description.Add("据说盘踞着一种叫{白野猪/Crimson}的怪物.");

            quest.TaskDescription.Add("杀掉{白野猪/Crimson}");

            quest.KillTasks.Add(new QuestKillTaskDefinition("白野猪"));

            registry.Quests.Register(quest);
        }
    }
}
