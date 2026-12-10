using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱女巫0.txt
    /// Key：Drops/地狱女巫0
    /// </summary>
    public sealed class Drops_地狱女巫0_99e5a342 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱女巫0");


            registry.Drops.Register(table);
        }
    }
}
