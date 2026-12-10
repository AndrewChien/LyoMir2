using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵重锤将.txt
    /// Key：Drops/幽灵重锤将
    /// </summary>
    public sealed class Drops_幽灵重锤将_6338e3c0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵重锤将");


            registry.Drops.Register(table);
        }
    }
}
