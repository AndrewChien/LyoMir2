using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱食人者0.txt
    /// Key：Drops/地狱食人者0
    /// </summary>
    public sealed class Drops_地狱食人者0_7edc7b5d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱食人者0");


            registry.Drops.Register(table);
        }
    }
}
