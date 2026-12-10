using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咩咩羊2.txt
    /// Key：Drops/咩咩羊2
    /// </summary>
    public sealed class Drops_咩咩羊2_b531b50e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咩咩羊2");


            registry.Drops.Register(table);
        }
    }
}
