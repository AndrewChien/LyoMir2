using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魂火.txt
    /// Key：Drops/魂火
    /// </summary>
    public sealed class Drops_魂火_dde24f3e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魂火");


            registry.Drops.Register(table);
        }
    }
}
