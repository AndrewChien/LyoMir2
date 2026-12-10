using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙虫.txt
    /// Key：Drops/沙虫
    /// </summary>
    public sealed class Drops_沙虫_d4ad18dc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 250u));

            registry.Drops.Register(table);
        }
    }
}
