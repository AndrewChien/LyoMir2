using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鬼战士0.txt
    /// Key：Drops/鬼战士0
    /// </summary>
    public sealed class Drops_鬼战士0_be46dbf1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鬼战士0");


            registry.Drops.Register(table);
        }
    }
}
