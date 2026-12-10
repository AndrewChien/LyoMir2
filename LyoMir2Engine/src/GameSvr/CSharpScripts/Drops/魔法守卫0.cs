using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法守卫0.txt
    /// Key：Drops/魔法守卫0
    /// </summary>
    public sealed class Drops_魔法守卫0_eb834f7d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法守卫0");


            registry.Drops.Register(table);
        }
    }
}
