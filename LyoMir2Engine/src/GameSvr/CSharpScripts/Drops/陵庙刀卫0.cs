using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙刀卫0.txt
    /// Key：Drops/陵庙刀卫0
    /// </summary>
    public sealed class Drops_陵庙刀卫0_24621cad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙刀卫0");


            registry.Drops.Register(table);
        }
    }
}
