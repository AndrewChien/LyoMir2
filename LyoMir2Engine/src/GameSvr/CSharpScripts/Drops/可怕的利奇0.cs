using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/可怕的利奇0.txt
    /// Key：Drops/可怕的利奇0
    /// </summary>
    public sealed class Drops_可怕的利奇0_4eb87ebb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/可怕的利奇0");


            registry.Drops.Register(table);
        }
    }
}
