using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异石怪兽德克纳0.txt
    /// Key：Drops/变异石怪兽德克纳0
    /// </summary>
    public sealed class Drops_变异石怪兽德克纳0_ff14970b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异石怪兽德克纳0");


            registry.Drops.Register(table);
        }
    }
}
