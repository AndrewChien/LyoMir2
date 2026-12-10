using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/道士高手.txt
    /// Key：Drops/道士高手
    /// </summary>
    public sealed class Drops_道士高手_e950b1aa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/道士高手");


            registry.Drops.Register(table);
        }
    }
}
