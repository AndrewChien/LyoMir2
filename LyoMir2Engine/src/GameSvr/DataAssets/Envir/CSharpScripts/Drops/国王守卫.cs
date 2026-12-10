using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/国王守卫.txt
    /// Key：Drops/国王守卫
    /// </summary>
    public sealed class Drops_国王守卫_7106d866 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/国王守卫");


            registry.Drops.Register(table);
        }
    }
}
