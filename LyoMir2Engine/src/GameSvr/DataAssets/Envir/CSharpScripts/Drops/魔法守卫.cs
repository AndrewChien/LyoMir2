using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法守卫.txt
    /// Key：Drops/魔法守卫
    /// </summary>
    public sealed class Drops_魔法守卫_e8f65767 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法守卫");


            registry.Drops.Register(table);
        }
    }
}
