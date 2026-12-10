using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔角大巫.txt
    /// Key：Drops/魔角大巫
    /// </summary>
    public sealed class Drops_魔角大巫_a718cb62 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔角大巫");


            registry.Drops.Register(table);
        }
    }
}
