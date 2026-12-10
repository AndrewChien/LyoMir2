using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰之守卫.txt
    /// Key：Drops/冰之守卫
    /// </summary>
    public sealed class Drops_冰之守卫_ca1020fc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰之守卫");


            registry.Drops.Register(table);
        }
    }
}
