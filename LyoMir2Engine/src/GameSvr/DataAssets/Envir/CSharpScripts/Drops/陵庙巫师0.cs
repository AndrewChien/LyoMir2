using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙巫师0.txt
    /// Key：Drops/陵庙巫师0
    /// </summary>
    public sealed class Drops_陵庙巫师0_afbef63b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙巫师0");


            registry.Drops.Register(table);
        }
    }
}
