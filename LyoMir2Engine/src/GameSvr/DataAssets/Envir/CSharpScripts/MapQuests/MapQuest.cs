using GameSvr.Scripting;

namespace LomScripts.MapQuests
{
    /// <summary>
    /// 自动生成：对齐 Envir/MapQuest.txt
    /// Key：MapQuests/MapQuest
    /// </summary>
    public sealed class MapQuest : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var mapQuest = new MapQuestDefinition("MapQuests/MapQuest");

            mapQuest.Add(
                mapName: "Q001",
                flag: 58,
                value: 0,
                monsterName: "骷髅精灵5",
                itemName: "*",
                questScriptName: "Q002");

            registry.MapQuests.Register(mapQuest);
        }
    }
}
