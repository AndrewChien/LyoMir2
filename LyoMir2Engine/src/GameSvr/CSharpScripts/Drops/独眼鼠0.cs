using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/独眼鼠0.txt
    /// Key：Drops/独眼鼠0
    /// </summary>
    public sealed class Drops_独眼鼠0_c9ddd8bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/独眼鼠0");


            registry.Drops.Register(table);
        }
    }
}
