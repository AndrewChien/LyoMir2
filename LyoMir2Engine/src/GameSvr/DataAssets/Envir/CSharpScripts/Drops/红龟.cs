using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红龟.txt
    /// Key：Drops/红龟
    /// </summary>
    public sealed class Drops_红龟_95d78741 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红龟");


            registry.Drops.Register(table);
        }
    }
}
