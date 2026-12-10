using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/149.txt
    /// Key：Quests/149
    /// </summary>
    public sealed class Quest_149_7f0095ce : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/149")
            {
            };

            quest.Description.Add("那么,让我再来考验考验你吧.");
            quest.Description.Add("通过我的测试,并带给我一份邪恶巨人油.");
            quest.Description.Add("如果你能顺利完成我的测试,");
            quest.Description.Add("我就告诉你如何获得赤血魔剑.");

            quest.CompletionDescription.Add("瓶子里翻滚着的是被我杀死的赤月恶魔的污秽血液...");
            quest.CompletionDescription.Add("如果你通过将恶魔之血涂抹在身上并手持恶魔之心,");
            quest.CompletionDescription.Add("将自己伪装成一个恶魔之人,");
            quest.CompletionDescription.Add("那么你就会获得赤血魔剑.");
            quest.CompletionDescription.Add("杀死赤月恶魔并解决这一些邪恶的根源,就靠你了!");
            quest.CompletionDescription.Add("赤月恶魔很强大,请和其他英雄一起组队杀死它.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("邪恶巨人油"));

            registry.Quests.Register(quest);
        }
    }
}
