using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/掷斧骷髅.txt
    /// Key：Drops/掷斧骷髅
    /// </summary>
    public sealed class Drops_掷斧骷髅_be8ca065 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/掷斧骷髅");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 200u));
            table.Drops.Add(DropEntryDefinition.Item(60, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(60, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(90, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(100, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(150, "青铜斧"));
            table.Drops.Add(DropEntryDefinition.Item(150, "钢铁斧"));
            table.Drops.Add(DropEntryDefinition.Item(160, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(160, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(200, "凌风"));
            table.Drops.Add(DropEntryDefinition.Item(200, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(80, "黑色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "黑檀项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "黄色水晶项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(80, "小手镯"));
            table.Drops.Add(DropEntryDefinition.Item(150, "银手镯"));
            table.Drops.Add(DropEntryDefinition.Item(150, "大手镯"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(500, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(60, "古铜戒指"));
            table.Drops.Add(DropEntryDefinition.Item(80, "牛角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(80, "六角戒指"));
            table.Drops.Add(DropEntryDefinition.Item(80, "玻璃戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(25, "骨头"));
            table.Drops.Add(DropEntryDefinition.Item(50, "大骨头"));
            table.Drops.Add(DropEntryDefinition.Item(2, "骷髅骨", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "骷髅头", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
