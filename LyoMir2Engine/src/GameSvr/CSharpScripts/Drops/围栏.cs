using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/围栏.txt
    /// Key：Drops/围栏
    /// </summary>
    public sealed class Drops_围栏_c23dc6f0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/围栏");


            registry.Drops.Register(table);
        }
    }
}
