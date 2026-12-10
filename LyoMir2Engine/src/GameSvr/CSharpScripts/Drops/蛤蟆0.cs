using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛤蟆0.txt
    /// Key：Drops/蛤蟆0
    /// </summary>
    public sealed class Drops_蛤蟆0_c70eb738 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛤蟆0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(4, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(4, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(4, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(4, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(4, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(4, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(4, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(4, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药"));

            registry.Drops.Register(table);
        }
    }
}
