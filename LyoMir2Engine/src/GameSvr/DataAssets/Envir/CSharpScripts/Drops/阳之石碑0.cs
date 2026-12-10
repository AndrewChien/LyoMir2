using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阳之石碑0.txt
    /// Key：Drops/阳之石碑0
    /// </summary>
    public sealed class Drops_阳之石碑0_887d70f7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阳之石碑0");


            registry.Drops.Register(table);
        }
    }
}
