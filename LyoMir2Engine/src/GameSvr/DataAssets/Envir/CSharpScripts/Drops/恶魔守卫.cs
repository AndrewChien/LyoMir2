using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/恶魔守卫.txt
    /// Key：Drops/恶魔守卫
    /// </summary>
    public sealed class Drops_恶魔守卫_cfff474e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/恶魔守卫");


            registry.Drops.Register(table);
        }
    }
}
