using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/165.txt
    /// Key：Quests/165
    /// </summary>
    public sealed class Quest_165_93843389 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/165")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("拜访 {盟重省/Yellow} 光辉团 {研究员/LimeGreen}");
            quest.Description.Add("传达要确认盟重省其他怪物的信息");

            quest.TaskDescription.Add("与盟重省光辉团研究员交谈");

            quest.SelectRewards.Add(new QuestItemRewardDefinition("破坏强化水5"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("魔力强化水5"));
            quest.SelectRewards.Add(new QuestItemRewardDefinition("道力强化水5"));

            registry.Quests.Register(quest);
        }
    }
}
