using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沼泽战士.txt
    /// Key：Drops/沼泽战士
    /// </summary>
    public sealed class Drops_沼泽战士_5951b61b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沼泽战士");


            registry.Drops.Register(table);
        }
    }
}
