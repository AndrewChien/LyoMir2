using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/65.txt
    /// Key：Quests/65
    /// </summary>
    public sealed class Quest_65_d192796a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/65")
            {
                ExpReward = 15000,
                GoldReward = 15000,
            };

            quest.Description.Add("你好旅行者,一只{僵尸/Crimson}在几天前杀了我的宠物.");
            quest.Description.Add("请你帮我复仇,杀光他们!");

            quest.TaskDescription.Add("前往{废矿/Yellow}消灭10只{萨满僵尸/Crimson}.");

            quest.KillTasks.Add(new QuestKillTaskDefinition("萨满僵尸", count: 10));

            registry.Quests.Register(quest);
        }
    }
}
