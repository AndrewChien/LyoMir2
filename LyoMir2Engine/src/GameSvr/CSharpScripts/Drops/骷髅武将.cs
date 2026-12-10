using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅武将.txt
    /// Key：Drops/骷髅武将
    /// </summary>
    public sealed class Drops_骷髅武将_1fdb926f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅武将");


            registry.Drops.Register(table);
        }
    }
}
