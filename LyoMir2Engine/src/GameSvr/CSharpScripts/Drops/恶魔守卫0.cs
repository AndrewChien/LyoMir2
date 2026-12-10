using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/恶魔守卫0.txt
    /// Key：Drops/恶魔守卫0
    /// </summary>
    public sealed class Drops_恶魔守卫0_17ceb5b1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/恶魔守卫0");


            registry.Drops.Register(table);
        }
    }
}
