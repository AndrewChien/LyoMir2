using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑暗吞噬者.txt
    /// Key：Drops/黑暗吞噬者
    /// </summary>
    public sealed class Drops_黑暗吞噬者_06eb62de : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑暗吞噬者");


            registry.Drops.Register(table);
        }
    }
}
