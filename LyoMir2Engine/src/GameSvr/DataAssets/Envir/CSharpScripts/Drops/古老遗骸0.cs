using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古老遗骸0.txt
    /// Key：Drops/古老遗骸0
    /// </summary>
    public sealed class Drops_古老遗骸0_42f5f9ea : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古老遗骸0");


            registry.Drops.Register(table);
        }
    }
}
