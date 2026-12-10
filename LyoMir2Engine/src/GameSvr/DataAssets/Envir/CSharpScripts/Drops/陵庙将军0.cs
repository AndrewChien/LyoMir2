using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙将军0.txt
    /// Key：Drops/陵庙将军0
    /// </summary>
    public sealed class Drops_陵庙将军0_3eb4dea0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙将军0");


            registry.Drops.Register(table);
        }
    }
}
