using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阴之石碑0.txt
    /// Key：Drops/阴之石碑0
    /// </summary>
    public sealed class Drops_阴之石碑0_d159256c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阴之石碑0");


            registry.Drops.Register(table);
        }
    }
}
