using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古老遗骸.txt
    /// Key：Drops/古老遗骸
    /// </summary>
    public sealed class Drops_古老遗骸_074934aa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古老遗骸");


            registry.Drops.Register(table);
        }
    }
}
