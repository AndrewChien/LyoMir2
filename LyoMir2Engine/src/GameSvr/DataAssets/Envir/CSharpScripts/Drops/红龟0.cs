using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红龟0.txt
    /// Key：Drops/红龟0
    /// </summary>
    public sealed class Drops_红龟0_62d1415e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红龟0");


            registry.Drops.Register(table);
        }
    }
}
