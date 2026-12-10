using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/103.txt
    /// Key：Quests/103
    /// </summary>
    public sealed class Quest_103_81812ad7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/103")
            {
                ExpReward = 88000,
                GoldReward = 88000,
            };

            quest.Description.Add("有人向你提起过死亡山谷的{地牢/Yellow}吗?");
            quest.Description.Add("那里生活着许多体型异常巨大的虫子.");
            quest.Description.Add("许多年前我还去过那里.");
            quest.Description.Add("我曾想从{跳跳蜂/Crimson}身上获得一些{昆虫标本/LightSteelBlue},");
            quest.Description.Add("但是没有成功.冒险者,你能帮帮我吗?");

            quest.TaskDescription.Add("猎杀{跳跳蜂/Crimson}并收集一些{昆虫标本/LightSteelBlue}");
            quest.TaskDescription.Add("它们生活在死亡山谷的{地牢/Yellow}之中");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("昆虫标本", count: 5));

            registry.Quests.Register(quest);
        }
    }
}
