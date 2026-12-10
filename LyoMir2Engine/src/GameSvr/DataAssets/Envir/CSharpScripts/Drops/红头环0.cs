using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红头环0.txt
    /// Key：Drops/红头环0
    /// </summary>
    public sealed class Drops_红头环0_f5e4a916 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红头环0");


            registry.Drops.Register(table);
        }
    }
}
