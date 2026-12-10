using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/WarpGate.txt
    /// Key：Drops/WarpGate
    /// </summary>
    public sealed class Drops_WarpGate_6fa9c5f6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/WarpGate");


            registry.Drops.Register(table);
        }
    }
}
