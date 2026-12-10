using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水之守卫.txt
    /// Key：Drops/水之守卫
    /// </summary>
    public sealed class Drops_水之守卫_d505c252 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水之守卫");


            registry.Drops.Register(table);
        }
    }
}
