using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/乌木树0.txt
    /// Key：Drops/乌木树0
    /// </summary>
    public sealed class Drops_乌木树0_1815265e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/乌木树0");


            registry.Drops.Register(table);
        }
    }
}
