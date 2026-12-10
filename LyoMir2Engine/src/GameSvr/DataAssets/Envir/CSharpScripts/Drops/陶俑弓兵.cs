using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陶俑弓兵.txt
    /// Key：Drops/陶俑弓兵
    /// </summary>
    public sealed class Drops_陶俑弓兵_1d6385e0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陶俑弓兵");


            registry.Drops.Register(table);
        }
    }
}
