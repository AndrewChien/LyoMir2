using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鱼叉杀手0.txt
    /// Key：Drops/鱼叉杀手0
    /// </summary>
    public sealed class Drops_鱼叉杀手0_45f3e384 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鱼叉杀手0");


            registry.Drops.Register(table);
        }
    }
}
