using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弓箭守卫3.txt
    /// Key：Drops/弓箭守卫3
    /// </summary>
    public sealed class Drops_弓箭守卫3_9aec3139 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弓箭守卫3");


            registry.Drops.Register(table);
        }
    }
}
