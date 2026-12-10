using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陶俑枪兵.txt
    /// Key：Drops/陶俑枪兵
    /// </summary>
    public sealed class Drops_陶俑枪兵_2f702ef8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陶俑枪兵");


            registry.Drops.Register(table);
        }
    }
}
