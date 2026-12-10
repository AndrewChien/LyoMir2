using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/51.txt
    /// Key：Quests/51
    /// </summary>
    public sealed class Quest_51_8059700d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/51")
            {
                ExpReward = 2195,
                GoldReward = 2900,
            };

            quest.Description.Add("你知道{食人花茶/LightSteelBlue}吗?那是这片大陆上最好的茶.");
            quest.Description.Add("我想弄一些来,但是这可不是件容易事儿.");
            quest.Description.Add("你能向{工艺夫人/LimeGreen}要一杯{食人花茶/LightSteelBlue}给我吗?");

            registry.Quests.Register(quest);
        }
    }
}
