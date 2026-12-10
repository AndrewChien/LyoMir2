using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水之守卫0.txt
    /// Key：Drops/水之守卫0
    /// </summary>
    public sealed class Drops_水之守卫0_e2eef79f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水之守卫0");


            registry.Drops.Register(table);
        }
    }
}
