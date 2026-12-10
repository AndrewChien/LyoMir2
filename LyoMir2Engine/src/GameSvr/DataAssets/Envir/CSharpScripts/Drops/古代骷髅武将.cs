using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅武将.txt
    /// Key：Drops/古代骷髅武将
    /// </summary>
    public sealed class Drops_古代骷髅武将_b80fa0f6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅武将");


            registry.Drops.Register(table);
        }
    }
}
