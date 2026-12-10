using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红头环.txt
    /// Key：Drops/红头环
    /// </summary>
    public sealed class Drops_红头环_e80f0643 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红头环");


            registry.Drops.Register(table);
        }
    }
}
