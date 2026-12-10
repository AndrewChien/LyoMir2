using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗骸骷髅0.txt
    /// Key：Drops/遗骸骷髅0
    /// </summary>
    public sealed class Drops_遗骸骷髅0_21cdd1c6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗骸骷髅0");


            registry.Drops.Register(table);
        }
    }
}
