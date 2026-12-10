using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/僵尸1.txt
    /// Key：Drops/僵尸1
    /// </summary>
    public sealed class Drops_僵尸1_080a2744 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/僵尸1");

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
            table.Drops.Add(DropEntryDefinition.Item(100, "基本剑术"));
            table.Drops.Add(DropEntryDefinition.Item(100, "火球术"));
            table.Drops.Add(DropEntryDefinition.Item(100, "治愈术"));
            table.Drops.Add(DropEntryDefinition.Item(100, "绝命剑法"));
            table.Drops.Add(DropEntryDefinition.Item(100, "抗拒火环"));
            table.Drops.Add(DropEntryDefinition.Item(100, "诱惑之光"));
            table.Drops.Add(DropEntryDefinition.Item(100, "精神力战法"));
            table.Drops.Add(DropEntryDefinition.Item(100, "施毒术"));
            table.Drops.Add(DropEntryDefinition.Item(200, "雷电术"));
            table.Drops.Add(DropEntryDefinition.Item(200, "大火球"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灵魂火符"));
            table.Drops.Add(DropEntryDefinition.Item(200, "召唤骷髅"));
            table.Drops.Add(DropEntryDefinition.Item(200, "瞬息移动"));
            table.Drops.Add(DropEntryDefinition.Item(200, "攻杀剑术"));
            table.Drops.Add(DropEntryDefinition.Item(200, "地狱火"));
            table.Drops.Add(DropEntryDefinition.Item(200, "风剑术"));
            table.Drops.Add(DropEntryDefinition.Item(250, "隐身术"));
            table.Drops.Add(DropEntryDefinition.Item(250, "集体隐身术"));
            table.Drops.Add(DropEntryDefinition.Item(250, "爆裂火焰"));
            table.Drops.Add(DropEntryDefinition.Item(250, "火墙"));
            table.Drops.Add(DropEntryDefinition.Item(250, "幽灵盾"));
            table.Drops.Add(DropEntryDefinition.Item(250, "体迅风"));
            table.Drops.Add(DropEntryDefinition.Item(500, "刺杀剑术"));
            table.Drops.Add(DropEntryDefinition.Item(500, "疾光电影"));
            table.Drops.Add(DropEntryDefinition.Item(500, "心灵启示"));
            table.Drops.Add(DropEntryDefinition.Item(500, "神圣战甲术"));
            table.Drops.Add(DropEntryDefinition.Item(500, "拔刀术"));
            table.Drops.Add(DropEntryDefinition.Item(2, "僵尸之眼", questRequired: true));
            table.Drops.Add(DropEntryDefinition.Item(2, "稀有铜矿", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
