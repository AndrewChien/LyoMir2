using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的修炼剑士.txt
    /// Key：Drops/变异的修炼剑士
    /// </summary>
    public sealed class Drops_变异的修炼剑士_f42adc70 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的修炼剑士");


            registry.Drops.Register(table);
        }
    }
}
