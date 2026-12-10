using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/29.txt
    /// Key：Quests/29
    /// </summary>
    public sealed class Quest_29_c70cc57d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/29")
            {
                ExpReward = 2100,
                GoldReward = 3000,
            };

            quest.Description.Add("请帮我个忙");
            quest.Description.Add("你能帮我把这东西交给{毒蛇山谷/Yellow}的{Bradly/LimeGreen}吗? ");
            quest.Description.Add("他的{修复油/LightSteelBlue}用光了,但他却急需修理武器");
            quest.Description.Add("请尽快带给他,拜托了");

            quest.TaskDescription.Add("把{修复油/LightSteelBlue}交给{Bradly/LimeGreen}");

            quest.CarryItems.Add(new QuestItemTaskDefinition("修复油", count: 2));

            registry.Quests.Register(quest);
        }
    }
}
