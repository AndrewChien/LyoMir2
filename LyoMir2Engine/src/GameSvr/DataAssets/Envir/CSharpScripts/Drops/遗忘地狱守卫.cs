using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗忘地狱守卫.txt
    /// Key：Drops/遗忘地狱守卫
    /// </summary>
    public sealed class Drops_遗忘地狱守卫_2b0a59e8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗忘地狱守卫");


            registry.Drops.Register(table);
        }
    }
}
