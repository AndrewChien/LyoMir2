using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/风尘0.txt
    /// Key：Drops/风尘0
    /// </summary>
    public sealed class Drops_风尘0_77ad5641 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/风尘0");


            registry.Drops.Register(table);
        }
    }
}
