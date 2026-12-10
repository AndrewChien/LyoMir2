using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔角幻术师.txt
    /// Key：Drops/魔角幻术师
    /// </summary>
    public sealed class Drops_魔角幻术师_71748bbd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔角幻术师");


            registry.Drops.Register(table);
        }
    }
}
