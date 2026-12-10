using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽战士0.txt
    /// Key：Drops/半兽战士0
    /// </summary>
    public sealed class Drops_半兽战士0_cf9e6fa3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽战士0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 300u));
            table.Drops.Add(DropEntryDefinition.Item(90, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(90, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(100, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(100, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(120, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(220, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(70, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(70, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(70, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(110, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(60, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(80, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "皮制手套"));
            table.Drops.Add(DropEntryDefinition.Item(400, "钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(230, "兽皮腰带"));
            table.Drops.Add(DropEntryDefinition.Item(120, "布鞋"));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(600, "太阳水"));

            registry.Drops.Register(table);
        }
    }
}
