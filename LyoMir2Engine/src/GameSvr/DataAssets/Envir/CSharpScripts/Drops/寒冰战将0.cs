using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰战将0.txt
    /// Key：Drops/寒冰战将0
    /// </summary>
    public sealed class Drops_寒冰战将0_32201811 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰战将0");


            registry.Drops.Register(table);
        }
    }
}
