using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰守将0.txt
    /// Key：Drops/寒冰守将0
    /// </summary>
    public sealed class Drops_寒冰守将0_86fce216 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰守将0");


            registry.Drops.Register(table);
        }
    }
}
