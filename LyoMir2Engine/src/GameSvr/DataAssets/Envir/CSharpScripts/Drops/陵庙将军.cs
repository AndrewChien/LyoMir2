using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙将军.txt
    /// Key：Drops/陵庙将军
    /// </summary>
    public sealed class Drops_陵庙将军_6da0af12 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙将军");


            registry.Drops.Register(table);
        }
    }
}
