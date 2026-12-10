using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的利奇.txt
    /// Key：Drops/变异的利奇
    /// </summary>
    public sealed class Drops_变异的利奇_f45f0647 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的利奇");


            registry.Drops.Register(table);
        }
    }
}
