using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鬼豚王.txt
    /// Key：Drops/鬼豚王
    /// </summary>
    public sealed class Drops_鬼豚王_bd82af8a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鬼豚王");


            registry.Drops.Register(table);
        }
    }
}
