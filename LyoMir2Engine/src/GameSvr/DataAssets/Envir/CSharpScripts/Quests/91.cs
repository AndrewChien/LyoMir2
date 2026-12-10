using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/91.txt
    /// Key：Quests/91
    /// </summary>
    public sealed class Quest_91_df675e7a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/91")
            {
                ExpReward = 35000,
                GoldReward = 35000,
            };

            quest.Description.Add("旅行者,请帮帮我");
            quest.Description.Add("我在 {丛林迷宫/Yellow} 砍树时把 {旧斧子/LightSteelBlue} 弄丢了");
            quest.Description.Add("我觉得是被花吻蜘蛛偷走了,你能帮我找回吗?");

            quest.TaskDescription.Add("击杀 {花吻蜘蛛/Crimson} 并找回 {旧斧子/LightSteelBlue}");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("旧斧子"));

            registry.Quests.Register(quest);
        }
    }
}
