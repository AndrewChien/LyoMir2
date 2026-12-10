using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱守门人.txt
    /// Key：Drops/地狱守门人
    /// </summary>
    public sealed class Drops_地狱守门人_04b0a593 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱守门人");


            registry.Drops.Register(table);
        }
    }
}
