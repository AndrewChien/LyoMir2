using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魂火0.txt
    /// Key：Drops/魂火0
    /// </summary>
    public sealed class Drops_魂火0_ca8762e0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魂火0");


            registry.Drops.Register(table);
        }
    }
}
