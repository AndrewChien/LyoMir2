using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/麒麟0.txt
    /// Key：Drops/麒麟0
    /// </summary>
    public sealed class Drops_麒麟0_719b613b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/麒麟0");


            registry.Drops.Register(table);
        }
    }
}
