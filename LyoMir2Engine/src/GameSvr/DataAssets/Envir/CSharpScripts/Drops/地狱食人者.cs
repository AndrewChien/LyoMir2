using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱食人者.txt
    /// Key：Drops/地狱食人者
    /// </summary>
    public sealed class Drops_地狱食人者_edf618b8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱食人者");


            registry.Drops.Register(table);
        }
    }
}
