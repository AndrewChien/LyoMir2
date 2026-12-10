using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风震0.txt
    /// Key：Drops/风震0
    /// </summary>
    public sealed class Drops_风震0_babb655f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风震0");


            registry.Drops.Register(table);
        }
    }
}
