using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/多角虫0.txt
    /// Key：Drops/多角虫0
    /// </summary>
    public sealed class Drops_多角虫0_3d8c6f27 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/多角虫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(6, "木剑"));
            table.Drops.Add(DropEntryDefinition.Item(6, "虎牙刀"));
            table.Drops.Add(DropEntryDefinition.Item(9, "匕首"));
            table.Drops.Add(DropEntryDefinition.Item(9, "乌木剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(12, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(22, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(40, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(40, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(40, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(40, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "布衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(6, "金项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "传统项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(70, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(70, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(70, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(8, "铁手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "皮制手套"));
            table.Drops.Add(DropEntryDefinition.Item(40, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "钢手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(6, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(11, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6, "体力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(6, "魔力恢复药"));
            table.Drops.Add(DropEntryDefinition.Item(10, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(14, "基本剑术"));
            table.Drops.Add(DropEntryDefinition.Item(14, "火球术"));
            table.Drops.Add(DropEntryDefinition.Item(14, "治愈术"));
            table.Drops.Add(DropEntryDefinition.Item(14, "绝命剑法"));
            table.Drops.Add(DropEntryDefinition.Item(14, "精神力战法"));
            table.Drops.Add(DropEntryDefinition.Item(24, "抗拒火环"));
            table.Drops.Add(DropEntryDefinition.Item(24, "施毒术"));

            registry.Drops.Register(table);
        }
    }
}
