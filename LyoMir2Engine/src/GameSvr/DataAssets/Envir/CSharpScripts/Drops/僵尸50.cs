using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/僵尸50.txt
    /// Key：Drops/僵尸50
    /// </summary>
    public sealed class Drops_僵尸50_371272c2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/僵尸50");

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
            table.Drops.Add(DropEntryDefinition.Item(10, "基本剑术"));
            table.Drops.Add(DropEntryDefinition.Item(10, "火球术"));
            table.Drops.Add(DropEntryDefinition.Item(10, "治愈术"));
            table.Drops.Add(DropEntryDefinition.Item(10, "绝命剑法"));
            table.Drops.Add(DropEntryDefinition.Item(10, "抗拒火环"));
            table.Drops.Add(DropEntryDefinition.Item(10, "诱惑之光"));
            table.Drops.Add(DropEntryDefinition.Item(10, "精神力战法"));
            table.Drops.Add(DropEntryDefinition.Item(10, "施毒术"));
            table.Drops.Add(DropEntryDefinition.Item(20, "雷电术"));
            table.Drops.Add(DropEntryDefinition.Item(20, "大火球"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灵魂火符"));
            table.Drops.Add(DropEntryDefinition.Item(20, "召唤骷髅"));
            table.Drops.Add(DropEntryDefinition.Item(20, "瞬息移动"));
            table.Drops.Add(DropEntryDefinition.Item(20, "攻杀剑术"));
            table.Drops.Add(DropEntryDefinition.Item(20, "地狱火"));
            table.Drops.Add(DropEntryDefinition.Item(20, "风剑术"));
            table.Drops.Add(DropEntryDefinition.Item(25, "隐身术"));
            table.Drops.Add(DropEntryDefinition.Item(25, "集体隐身术"));
            table.Drops.Add(DropEntryDefinition.Item(25, "爆裂火焰"));
            table.Drops.Add(DropEntryDefinition.Item(25, "火墙"));
            table.Drops.Add(DropEntryDefinition.Item(25, "幽灵盾"));
            table.Drops.Add(DropEntryDefinition.Item(25, "体迅风"));
            table.Drops.Add(DropEntryDefinition.Item(50, "刺杀剑术"));
            table.Drops.Add(DropEntryDefinition.Item(50, "疾光电影"));
            table.Drops.Add(DropEntryDefinition.Item(50, "心灵启示"));
            table.Drops.Add(DropEntryDefinition.Item(50, "神圣战甲术"));
            table.Drops.Add(DropEntryDefinition.Item(50, "拔刀术"));
            table.Drops.Add(DropEntryDefinition.Item(2, "僵尸之眼", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "稀有铜矿", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
