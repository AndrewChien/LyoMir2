using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原奴役0.txt
    /// Key：Drops/雪原奴役0
    /// </summary>
    public sealed class Drops_雪原奴役0_f18989af : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原奴役0");


            registry.Drops.Register(table);
        }
    }
}
