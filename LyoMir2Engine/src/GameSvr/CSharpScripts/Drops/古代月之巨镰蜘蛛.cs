using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之巨镰蜘蛛.txt
    /// Key：Drops/古代月之巨镰蜘蛛
    /// </summary>
    public sealed class Drops_古代月之巨镰蜘蛛_15a2f29f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之巨镰蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
