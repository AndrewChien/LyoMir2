using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅精灵10.txt
    /// Key：Drops/骷髅精灵10
    /// </summary>
    public sealed class Drops_骷髅精灵10_b085b8b2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅精灵10");


            registry.Drops.Register(table);
        }
    }
}
