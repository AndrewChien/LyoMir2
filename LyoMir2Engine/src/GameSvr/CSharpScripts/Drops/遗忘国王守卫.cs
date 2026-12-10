using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗忘国王守卫.txt
    /// Key：Drops/遗忘国王守卫
    /// </summary>
    public sealed class Drops_遗忘国王守卫_c867016f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗忘国王守卫");


            registry.Drops.Register(table);
        }
    }
}
