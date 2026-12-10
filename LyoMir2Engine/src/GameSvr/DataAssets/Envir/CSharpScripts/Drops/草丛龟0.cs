using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/草丛龟0.txt
    /// Key：Drops/草丛龟0
    /// </summary>
    public sealed class Drops_草丛龟0_fab69e7d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/草丛龟0");


            registry.Drops.Register(table);
        }
    }
}
