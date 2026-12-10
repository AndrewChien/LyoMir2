using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原奴役.txt
    /// Key：Drops/雪原奴役
    /// </summary>
    public sealed class Drops_雪原奴役_3beb5c30 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原奴役");


            registry.Drops.Register(table);
        }
    }
}
