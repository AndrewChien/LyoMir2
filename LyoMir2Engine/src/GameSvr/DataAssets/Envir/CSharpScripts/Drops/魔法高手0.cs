using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法高手0.txt
    /// Key：Drops/魔法高手0
    /// </summary>
    public sealed class Drops_魔法高手0_c0afd7a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法高手0");


            registry.Drops.Register(table);
        }
    }
}
