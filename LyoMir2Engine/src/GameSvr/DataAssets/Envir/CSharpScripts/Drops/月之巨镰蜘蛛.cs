using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之巨镰蜘蛛.txt
    /// Key：Drops/月之巨镰蜘蛛
    /// </summary>
    public sealed class Drops_月之巨镰蜘蛛_fc6d8169 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之巨镰蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
