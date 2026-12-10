using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/电光牛魔0.txt
    /// Key：Drops/电光牛魔0
    /// </summary>
    public sealed class Drops_电光牛魔0_65f8b296 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/电光牛魔0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 5250u));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(5, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(65, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(65, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(700, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(20, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(20, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(20, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(20, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(55, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(60, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(10, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(35, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(40, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(75, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(75, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "虎威戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "雪玉戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魔鬼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(800, "幻魔石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎戒指"));
            table.Drops.Add(DropEntryDefinition.Item(18, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(18, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(75, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(30, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(45, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(40, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(75, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎手镯"));
            table.Drops.Add(DropEntryDefinition.Item(800, "幻魔石手镯"));
            table.Drops.Add(DropEntryDefinition.Item(250, "雪玉手镯"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(15, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(45, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(45, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(45, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(300, "狂风项链"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎项链"));
            table.Drops.Add(DropEntryDefinition.Item(800, "幻魔石项链"));

            registry.Drops.Register(table);
        }
    }
}
