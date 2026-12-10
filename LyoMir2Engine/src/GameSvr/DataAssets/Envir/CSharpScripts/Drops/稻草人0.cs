using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/稻草人0.txt
    /// Key：Drops/稻草人0
    /// </summary>
    public sealed class Drops_稻草人0_b668463e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/稻草人0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(5, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(5, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(10, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(10, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(8, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(40, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "姜茶", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
