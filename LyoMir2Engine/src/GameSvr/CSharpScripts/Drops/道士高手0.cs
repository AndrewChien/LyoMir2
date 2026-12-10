using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/道士高手0.txt
    /// Key：Drops/道士高手0
    /// </summary>
    public sealed class Drops_道士高手0_5ecf58d8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/道士高手0");


            registry.Drops.Register(table);
        }
    }
}
