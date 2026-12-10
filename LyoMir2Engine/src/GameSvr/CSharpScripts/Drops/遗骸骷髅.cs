using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗骸骷髅.txt
    /// Key：Drops/遗骸骷髅
    /// </summary>
    public sealed class Drops_遗骸骷髅_84da58dd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗骸骷髅");


            registry.Drops.Register(table);
        }
    }
}
