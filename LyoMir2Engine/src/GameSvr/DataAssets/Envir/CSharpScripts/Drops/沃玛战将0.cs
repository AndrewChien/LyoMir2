using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛战将0.txt
    /// Key：Drops/沃玛战将0
    /// </summary>
    public sealed class Drops_沃玛战将0_a2b53e6b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛战将0");


            registry.Drops.Register(table);
        }
    }
}
