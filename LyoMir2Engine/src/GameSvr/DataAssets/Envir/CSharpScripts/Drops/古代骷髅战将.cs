using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅战将.txt
    /// Key：Drops/古代骷髅战将
    /// </summary>
    public sealed class Drops_古代骷髅战将_ee55da8e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅战将");


            registry.Drops.Register(table);
        }
    }
}
