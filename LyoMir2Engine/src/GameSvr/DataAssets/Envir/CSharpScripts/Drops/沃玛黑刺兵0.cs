using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛黑刺兵0.txt
    /// Key：Drops/沃玛黑刺兵0
    /// </summary>
    public sealed class Drops_沃玛黑刺兵0_e929e7eb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛黑刺兵0");


            registry.Drops.Register(table);
        }
    }
}
