using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/焱门客0.txt
    /// Key：Drops/焱门客0
    /// </summary>
    public sealed class Drops_焱门客0_cf85bafc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/焱门客0");


            registry.Drops.Register(table);
        }
    }
}
