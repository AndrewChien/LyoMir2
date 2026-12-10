using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/丹墨0.txt
    /// Key：Drops/丹墨0
    /// </summary>
    public sealed class Drops_丹墨0_42c1f6eb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/丹墨0");


            registry.Drops.Register(table);
        }
    }
}
