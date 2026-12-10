using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弓箭守卫0.txt
    /// Key：Drops/弓箭守卫0
    /// </summary>
    public sealed class Drops_弓箭守卫0_bf25c81f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弓箭守卫0");


            registry.Drops.Register(table);
        }
    }
}
