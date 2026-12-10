using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/44.txt
    /// Key：Quests/44
    /// </summary>
    public sealed class Quest_44_91bc74d5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/44")
            {
                ExpReward = 4035,
                GoldReward = 5550,
            };

            quest.Description.Add("你是来帮我的吗?这是真的吗?");
            quest.Description.Add("太谢谢你了.我很少出门,也没什么邻居.");
            quest.Description.Add("我女儿被{红蛇/Crimson}袭击了,蛇毒深入骨髓.");
            quest.Description.Add("我听说有一个著名的医生,");
            quest.Description.Add("他叫{Sandford/LimeGreen}就住在{潘夜岛/Yellow}.");

            quest.TaskDescription.Add("拜访{Sandford/LimeGreen}来挽救她的女儿");

            registry.Quests.Register(quest);
        }
    }
}
