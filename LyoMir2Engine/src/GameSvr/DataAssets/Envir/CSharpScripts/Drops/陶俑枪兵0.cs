using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陶俑枪兵0.txt
    /// Key：Drops/陶俑枪兵0
    /// </summary>
    public sealed class Drops_陶俑枪兵0_0e16658c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陶俑枪兵0");


            registry.Drops.Register(table);
        }
    }
}
