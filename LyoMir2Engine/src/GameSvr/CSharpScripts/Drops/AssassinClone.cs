using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/AssassinClone.txt
    /// Key：Drops/AssassinClone
    /// </summary>
    public sealed class Drops_AssassinClone_3c135bba : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/AssassinClone");


            registry.Drops.Register(table);
        }
    }
}
