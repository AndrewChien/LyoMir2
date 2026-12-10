using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪堆.txt
    /// Key：Drops/雪堆
    /// </summary>
    public sealed class Drops_雪堆_020541ab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪堆");


            registry.Drops.Register(table);
        }
    }
}
