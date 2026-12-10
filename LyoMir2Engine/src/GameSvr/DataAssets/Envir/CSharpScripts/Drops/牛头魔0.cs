using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/牛头魔0.txt
    /// Key：Drops/牛头魔0
    /// </summary>
    public sealed class Drops_牛头魔0_18fd0fab : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/牛头魔0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 2250u));
            table.Drops.Add(DropEntryDefinition.Item(2, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(5, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(5, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(175, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(16, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(16, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(16, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(16, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(16, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(15, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(22, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(50, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(50, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(35, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(40, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(75, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(75, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "虎威戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "雪玉戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "魔鬼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "幻魔石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎戒指"));
            table.Drops.Add(DropEntryDefinition.Item(18, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(18, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(75, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(30, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(45, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "幻魔石手镯"));
            table.Drops.Add(DropEntryDefinition.Item(20, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(20, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(15, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(45, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(45, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(45, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(200, "狂风项链"));
            table.Drops.Add(DropEntryDefinition.Item(250, "破碎项链"));
            table.Drops.Add(DropEntryDefinition.Item(300, "幻魔石项链"));
            table.Drops.Add(DropEntryDefinition.Item(300, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(300, "绿魔石(大)"));

            registry.Drops.Register(table);
        }
    }
}
