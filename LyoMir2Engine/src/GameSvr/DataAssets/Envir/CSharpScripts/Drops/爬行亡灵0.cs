using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/爬行亡灵0.txt
    /// Key：Drops/爬行亡灵0
    /// </summary>
    public sealed class Drops_爬行亡灵0_250c1e3e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/爬行亡灵0");


            registry.Drops.Register(table);
        }
    }
}
