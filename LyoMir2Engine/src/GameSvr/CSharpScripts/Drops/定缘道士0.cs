using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/定缘道士0.txt
    /// Key：Drops/定缘道士0
    /// </summary>
    public sealed class Drops_定缘道士0_f8fe47ef : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/定缘道士0");


            registry.Drops.Register(table);
        }
    }
}
