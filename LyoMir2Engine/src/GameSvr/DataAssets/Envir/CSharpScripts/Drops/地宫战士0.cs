using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫战士0.txt
    /// Key：Drops/地宫战士0
    /// </summary>
    public sealed class Drops_地宫战士0_45822619 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫战士0");


            registry.Drops.Register(table);
        }
    }
}
