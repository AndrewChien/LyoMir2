using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵重锤将0.txt
    /// Key：Drops/幽灵重锤将0
    /// </summary>
    public sealed class Drops_幽灵重锤将0_629dad94 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵重锤将0");


            registry.Drops.Register(table);
        }
    }
}
