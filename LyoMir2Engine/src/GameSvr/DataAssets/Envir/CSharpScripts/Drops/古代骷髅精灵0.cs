using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代骷髅精灵0.txt
    /// Key：Drops/古代骷髅精灵0
    /// </summary>
    public sealed class Drops_古代骷髅精灵0_05670ddb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代骷髅精灵0");


            registry.Drops.Register(table);
        }
    }
}
