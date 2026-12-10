using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沉船恶灵0.txt
    /// Key：Drops/沉船恶灵0
    /// </summary>
    public sealed class Drops_沉船恶灵0_0ff3c61c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沉船恶灵0");


            registry.Drops.Register(table);
        }
    }
}
