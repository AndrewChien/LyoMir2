using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/僵尸2.txt
    /// Key：Drops/僵尸2
    /// </summary>
    public sealed class Drops_僵尸2_04c57b52 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/僵尸2");

            table.Drops.Add(DropEntryDefinition.GoldDrop(5, 175u));
            table.Drops.Add(DropEntryDefinition.Item(150, "青铜剑"));
            table.Drops.Add(DropEntryDefinition.Item(150, "暴虎刀"));
            table.Drops.Add(DropEntryDefinition.Item(150, "短剑"));
            table.Drops.Add(DropEntryDefinition.Item(150, "铁剑"));
            table.Drops.Add(DropEntryDefinition.Item(150, "青铜斧"));
            table.Drops.Add(DropEntryDefinition.Item(250, "八荒"));
            table.Drops.Add(DropEntryDefinition.Item(250, "海魂"));
            table.Drops.Add(DropEntryDefinition.Item(250, "半月"));
            table.Drops.Add(DropEntryDefinition.Item(250, "音速刀"));
            table.Drops.Add(DropEntryDefinition.Item(300, "钢铁斧"));
            table.Drops.Add(DropEntryDefinition.Item(350, "凌风"));
            table.Drops.Add(DropEntryDefinition.Item(350, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(350, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(350, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(350, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(250, "轻型盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(250, "轻型盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "青铜头盔"));
            table.Drops.Add(DropEntryDefinition.Item(175, "魔法头盔"));
            table.Drops.Add(DropEntryDefinition.Item(500, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "魔鬼项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "琥珀项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "凤凰明珠"));
            table.Drops.Add(DropEntryDefinition.Item(500, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(750, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(400, "蓝色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(30, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(2, "僵尸之眼", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "稀有铜矿", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
