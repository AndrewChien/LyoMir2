using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅士兵.txt
    /// Key：Drops/骷髅士兵
    /// </summary>
    public sealed class Drops_骷髅士兵_ddaaa93f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅士兵");


            registry.Drops.Register(table);
        }
    }
}
