using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/紫虎虫0.txt
    /// Key：Drops/紫虎虫0
    /// </summary>
    public sealed class Drops_紫虎虫0_acfafa2b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/紫虎虫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(200, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(15, "金铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(30, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(50, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(140, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(5, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(100, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "虫腿"));
            table.Drops.Add(DropEntryDefinition.Item(3, "虫眼"));
            table.Drops.Add(DropEntryDefinition.Item(4, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药手套", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "采药工具", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "绿草药", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
