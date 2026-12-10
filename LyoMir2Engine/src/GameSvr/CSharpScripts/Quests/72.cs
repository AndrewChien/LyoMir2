using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/72.txt
    /// Key：Quests/72
    /// </summary>
    public sealed class Quest_72_c3d4ec60 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/72")
            {
                ExpReward = 25570,
                GoldReward = 28500,
            };

            quest.Description.Add("谢谢你的帮助,勇敢的冒险者.");
            quest.Description.Add("现在请你回复{Helen/LimeGreen}告诉她这个好消息.");

            quest.TaskDescription.Add("与{Heleny/LimeGreen}交谈,他在{沃玛村/Yellow}");

            registry.Quests.Register(quest);
        }
    }
}
