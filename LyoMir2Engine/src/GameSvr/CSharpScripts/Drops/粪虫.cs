using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/粪虫.txt
    /// Key：Drops/粪虫
    /// </summary>
    public sealed class Drops_粪虫_b6942151 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/粪虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 300u));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(35, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(35, "魔力恢复药(大)"));

            registry.Drops.Register(table);
        }
    }
}
