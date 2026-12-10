using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗吞噬者0.txt
    /// Key：Drops/黑暗吞噬者0
    /// </summary>
    public sealed class Drops_黑暗吞噬者0_1aeae00a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗吞噬者0");


            registry.Drops.Register(table);
        }
    }
}
