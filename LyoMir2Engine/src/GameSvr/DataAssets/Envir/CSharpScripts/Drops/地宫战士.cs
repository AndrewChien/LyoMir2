using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫战士.txt
    /// Key：Drops/地宫战士
    /// </summary>
    public sealed class Drops_地宫战士_a77150b4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫战士");


            registry.Drops.Register(table);
        }
    }
}
