using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鱼叉杀手.txt
    /// Key：Drops/鱼叉杀手
    /// </summary>
    public sealed class Drops_鱼叉杀手_def396d5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鱼叉杀手");


            registry.Drops.Register(table);
        }
    }
}
