using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战士高手0.txt
    /// Key：Drops/战士高手0
    /// </summary>
    public sealed class Drops_战士高手0_057f952f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战士高手0");


            registry.Drops.Register(table);
        }
    }
}
