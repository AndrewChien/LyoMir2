using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/167.txt
    /// Key：Quests/167
    /// </summary>
    public sealed class Quest_167_0c1d0472 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/167")
            {
                ExpReward = 260000000,
            };

            quest.Description.Add("狩猎 {咒魔术士/Crimson} ");
            quest.Description.Add("收集 {咒魔术士的杖/LightSteelBlue} 20把");
            quest.Description.Add("收集 {异常咒魔珠/LightSteelBlue} 20个");
            quest.Description.Add("用来研究法杖与珠子之间对法力增幅的原理");

            quest.TaskDescription.Add("狩猎 {咒魔术士/Crimson} 收集 {咒魔术士的杖、异常咒魔珠/LightSteelBlue}");
            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            quest.ItemTasks.Add(new QuestItemTaskDefinition("咒魔术士的杖", count: 20));
            quest.ItemTasks.Add(new QuestItemTaskDefinition("异常咒魔珠", count: 20));

            registry.Quests.Register(quest);
        }
    }
}
