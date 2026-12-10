using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/粪虫0.txt
    /// Key：Drops/粪虫0
    /// </summary>
    public sealed class Drops_粪虫0_e5b55411 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/粪虫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 3000u));
            table.Drops.Add(DropEntryDefinition.Item(10000, "麻痹戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(大)"));

            registry.Drops.Register(table);
        }
    }
}
