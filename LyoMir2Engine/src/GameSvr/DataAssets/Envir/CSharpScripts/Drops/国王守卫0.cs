using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/国王守卫0.txt
    /// Key：Drops/国王守卫0
    /// </summary>
    public sealed class Drops_国王守卫0_49e9d5e0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/国王守卫0");


            registry.Drops.Register(table);
        }
    }
}
