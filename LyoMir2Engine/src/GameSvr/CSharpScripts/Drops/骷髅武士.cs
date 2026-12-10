using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅武士.txt
    /// Key：Drops/骷髅武士
    /// </summary>
    public sealed class Drops_骷髅武士_2a080efa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅武士");


            registry.Drops.Register(table);
        }
    }
}
