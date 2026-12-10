using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/僵尸30.txt
    /// Key：Drops/僵尸30
    /// </summary>
    public sealed class Drops_僵尸30_a2eda582 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/僵尸30");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 3750u));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(15, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(15, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(15, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜斧"));
            table.Drops.Add(DropEntryDefinition.Item(25, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(25, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(25, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(25, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(30, "钢铁斧"));
            table.Drops.Add(DropEntryDefinition.Item(35, "凌风"));
            table.Drops.Add(DropEntryDefinition.Item(35, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(35, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(35, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(35, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(25, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(25, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(15, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(17, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(50, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(75, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(40, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(50, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(3, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(10, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "僵尸之眼", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "稀有铜矿", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
