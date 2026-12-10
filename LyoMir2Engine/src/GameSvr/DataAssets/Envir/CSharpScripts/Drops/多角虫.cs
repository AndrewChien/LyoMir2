using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/多角虫.txt
    /// Key：Drops/多角虫
    /// </summary>
    public sealed class Drops_多角虫_0b46356f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/多角虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 150u));
            table.Drops.Add(DropEntryDefinition.Item(60, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(60, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(90, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(90, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(100, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(100, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(120, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(220, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(400, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(400, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(400, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(400, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(100, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(60, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(700, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(80, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "皮制手套"));
            table.Drops.Add(DropEntryDefinition.Item(400, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(60, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(110, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(60, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(60, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(100, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(140, "基本剑术"));
            table.Drops.Add(DropEntryDefinition.Item(140, "火球术"));
            table.Drops.Add(DropEntryDefinition.Item(140, "治愈术"));
            table.Drops.Add(DropEntryDefinition.Item(140, "绝命剑法"));
            table.Drops.Add(DropEntryDefinition.Item(140, "精神力战法"));
            table.Drops.Add(DropEntryDefinition.Item(240, "抗拒火环"));
            table.Drops.Add(DropEntryDefinition.Item(240, "施毒术"));

            registry.Drops.Register(table);
        }
    }
}
