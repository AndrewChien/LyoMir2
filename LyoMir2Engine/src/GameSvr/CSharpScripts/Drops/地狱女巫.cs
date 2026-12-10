using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱女巫.txt
    /// Key：Drops/地狱女巫
    /// </summary>
    public sealed class Drops_地狱女巫_80bee3f2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱女巫");


            registry.Drops.Register(table);
        }
    }
}
