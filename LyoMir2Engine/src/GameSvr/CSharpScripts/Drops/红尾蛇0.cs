using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红尾蛇0.txt
    /// Key：Drops/红尾蛇0
    /// </summary>
    public sealed class Drops_红尾蛇0_9e6ff654 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红尾蛇0");


            registry.Drops.Register(table);
        }
    }
}
