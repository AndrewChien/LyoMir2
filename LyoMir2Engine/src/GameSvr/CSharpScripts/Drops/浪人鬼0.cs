using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/浪人鬼0.txt
    /// Key：Drops/浪人鬼0
    /// </summary>
    public sealed class Drops_浪人鬼0_17ab7d3e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/浪人鬼0");


            registry.Drops.Register(table);
        }
    }
}
