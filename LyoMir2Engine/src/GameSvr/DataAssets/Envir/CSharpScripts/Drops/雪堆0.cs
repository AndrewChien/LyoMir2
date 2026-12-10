using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪堆0.txt
    /// Key：Drops/雪堆0
    /// </summary>
    public sealed class Drops_雪堆0_543dfcd1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪堆0");


            registry.Drops.Register(table);
        }
    }
}
