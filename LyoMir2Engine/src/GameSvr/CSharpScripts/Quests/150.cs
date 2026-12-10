using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/150.txt
    /// Key：Quests/150
    /// </summary>
    public sealed class Quest_150_406d3099 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/150")
            {
            };

            quest.Description.Add("现在要获得{恶魔之心/LightSteelBlue},你需要杀死{GreyEvilApes/Crimson}.");
            quest.Description.Add("当你穿过一扇隐藏的门时,你可以找到它们.");
            quest.Description.Add("你可以在5楼找到这扇门,朝向{KingsRoom(RedMoonEvil)/Yellow},在182:179走在拐角处,你将穿过隐藏的门.");

            quest.TaskDescription.Add("Kill {GreyEvilApes/Crimson} for the {EvilHeart/LightSteelBlue}.");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("EvilHeart"));

            registry.Quests.Register(quest);
        }
    }
}
