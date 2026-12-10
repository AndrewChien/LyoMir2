using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱守门人0.txt
    /// Key：Drops/地狱守门人0
    /// </summary>
    public sealed class Drops_地狱守门人0_2f66089d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱守门人0");


            registry.Drops.Register(table);
        }
    }
}
