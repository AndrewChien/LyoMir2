using GameSvr.Scripting;

namespace LomScripts.Quests.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Quests/174.txt
    /// Key：Quests/174
    /// </summary>
    public sealed class Quest_174_4bc0615f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var quest = new QuestDefinition("Quests/174")
            {
                ExpReward = 120000000,
            };

            quest.Description.Add("完成最终考验");
            quest.Description.Add("进入光辉团部长 {郭圭/LimeGreen} 身后的 {沙遗迹祠堂/Yellow} ");
            quest.Description.Add("击杀 {魔风石怪/Crimson}");

            quest.TaskDescription.Add("与沙遗迹地的光辉团部长交谈");

            quest.KillTasks.Add(new QuestKillTaskDefinition("魔风石怪"));

            registry.Quests.Register(quest);
        }
    }
}
