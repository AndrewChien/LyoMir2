using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅士兵0.txt
    /// Key：Drops/古代骷髅士兵0
    /// </summary>
    public sealed class Drops_古代骷髅士兵0_a5dd642c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅士兵0");


            registry.Drops.Register(table);
        }
    }
}
