using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/135.txt
    /// Key：Quests/135
    /// </summary>
    public sealed class Quest_135_ba344d14 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/135")
            {
                ExpReward = 961200,
                GoldReward = 136000,
            };

            quest.Description.Add("你好旅行者,据说在{石墓/Yellow}深处有个非常神秘的地方,");
            quest.Description.Add("去找到远古神石,那是连接{远古石墓/Yellow}的入口.");

            quest.TaskDescription.Add("在{石墓/Yellow}5层找到远古神石(272,85)");

            quest.FlagTasks.Add(new QuestFlagTaskDefinition(525, message: "Find the Stone in Stone Temple"));

            registry.Quests.Register(quest);
        }
    }
}
