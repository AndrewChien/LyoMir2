using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/GiGateWest.txt
    /// Key：Drops/GiGateWest
    /// </summary>
    public sealed class Drops_GiGateWest_4c5b069c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/GiGateWest");


            registry.Drops.Register(table);
        }
    }
}
