using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫虎虫.txt
    /// Key：Drops/紫虎虫
    /// </summary>
    public sealed class Drops_紫虎虫_084bf26f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫虎虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(2000, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(500, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(150, "金铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(300, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(500, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(1400, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(25, "虫腿"));
            table.Drops.Add(DropEntryDefinition.Item(30, "虫眼"));
            table.Drops.Add(DropEntryDefinition.Item(45, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药手套", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药工具", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "绿草药", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
