using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/萨满僵尸.txt
    /// Key：Drops/萨满僵尸
    /// </summary>
    public sealed class Drops_萨满僵尸_f83b4a6d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/萨满僵尸");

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
            table.Drops.Add(DropEntryDefinition.Item(500, "白金项链"));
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

            registry.Drops.Register(table);
        }
    }
}
