using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鬼战士.txt
    /// Key：Drops/鬼战士
    /// </summary>
    public sealed class Drops_鬼战士_d77c973c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鬼战士");


            registry.Drops.Register(table);
        }
    }
}
