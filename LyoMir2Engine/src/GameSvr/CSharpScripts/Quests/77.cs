using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/77.txt
    /// Key：Quests/77
    /// </summary>
    public sealed class Quest_77_755de80f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/77")
            {
                ExpReward = 3794,
                GoldReward = 4200,
            };

            quest.Description.Add("请帮向我的父亲{英勇/LimeGreen}复命,");
            quest.Description.Add("他是{梦村土城/Yellow}仓库二层的管理员");

            quest.CarryItems.Add(new QuestItemTaskDefinition("旧法袍"));

            registry.Quests.Register(quest);
        }
    }
}
