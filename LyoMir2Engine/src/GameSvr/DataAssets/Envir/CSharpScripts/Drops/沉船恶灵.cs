using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沉船恶灵.txt
    /// Key：Drops/沉船恶灵
    /// </summary>
    public sealed class Drops_沉船恶灵_e9236297 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沉船恶灵");


            registry.Drops.Register(table);
        }
    }
}
