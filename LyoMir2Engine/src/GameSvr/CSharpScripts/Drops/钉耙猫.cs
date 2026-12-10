using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/钉耙猫.txt
    /// Key：Drops/钉耙猫
    /// </summary>
    public sealed class Drops_钉耙猫_e6d7128c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/钉耙猫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 50u));
            table.Drops.Add(DropEntryDefinition.Item(10, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(30, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(30, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(500, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(50, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(60, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(90, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(80, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(9, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(150, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "姜茶", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
