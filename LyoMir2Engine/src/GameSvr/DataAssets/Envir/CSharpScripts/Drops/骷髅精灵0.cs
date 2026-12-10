using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅精灵0.txt
    /// Key：Drops/骷髅精灵0
    /// </summary>
    public sealed class Drops_骷髅精灵0_3f8204aa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅精灵0");


            registry.Drops.Register(table);
        }
    }
}
