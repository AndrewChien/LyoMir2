using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅战将0.txt
    /// Key：Drops/骷髅战将0
    /// </summary>
    public sealed class Drops_骷髅战将0_60073157 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅战将0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2000u));
            table.Drops.Add(DropEntryDefinition.Item(6, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(6, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(9, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(10, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜斧"));
            table.Drops.Add(DropEntryDefinition.Item(15, "钢铁斧"));
            table.Drops.Add(DropEntryDefinition.Item(16, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(16, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(16, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(16, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(20, "凌风"));
            table.Drops.Add(DropEntryDefinition.Item(20, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(15, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(8, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(9, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(9, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(9, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(8, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(15, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(15, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(50, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(6, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(8, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(8, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(8, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "赤燐石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "木青石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "晴岚石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "青云石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "绿魔石(小)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "骨头"));
            table.Drops.Add(DropEntryDefinition.Item(5, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(2, "骷髅骨", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "骷髅头", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
