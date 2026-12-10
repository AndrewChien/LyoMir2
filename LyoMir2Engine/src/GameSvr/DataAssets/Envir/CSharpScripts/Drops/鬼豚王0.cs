using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鬼豚王0.txt
    /// Key：Drops/鬼豚王0
    /// </summary>
    public sealed class Drops_鬼豚王0_dfad40f1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鬼豚王0");


            registry.Drops.Register(table);
        }
    }
}
