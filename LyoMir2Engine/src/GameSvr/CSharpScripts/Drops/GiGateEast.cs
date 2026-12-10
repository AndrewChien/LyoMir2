using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/GiGateEast.txt
    /// Key：Drops/GiGateEast
    /// </summary>
    public sealed class Drops_GiGateEast_908d6480 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/GiGateEast");


            registry.Drops.Register(table);
        }
    }
}
