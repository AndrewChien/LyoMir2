using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蛤蟆.txt
    /// Key：Drops/蛤蟆
    /// </summary>
    public sealed class Drops_蛤蟆_6ab31a8e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蛤蟆");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 50u));
            table.Drops.Add(DropEntryDefinition.Item(40, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(40, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(40, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(40, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(40, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(40, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(40, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药"));

            registry.Drops.Register(table);
        }
    }
}
