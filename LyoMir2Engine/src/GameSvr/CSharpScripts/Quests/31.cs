using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/31.txt
    /// Key：Quests/31
    /// </summary>
    public sealed class Quest_31_82f44dd0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/31")
            {
                ExpReward = 1100,
                GoldReward = 1500,
            };

            quest.Description.Add("这戒指看起来还不错");
            quest.Description.Add("请你帮我把这个戒指带给我的女儿{Melissa/LimeGreen}");
            quest.Description.Add("她需要一些帮助");

            quest.TaskDescription.Add("把{翡翠戒指/LightSteelBlue}带给{Melissa/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("翡翠戒指"));

            registry.Quests.Register(quest);
        }
    }
}
