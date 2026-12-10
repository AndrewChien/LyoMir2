using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/牛头魔.txt
    /// Key：Drops/牛头魔
    /// </summary>
    public sealed class Drops_牛头魔_8e935de8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/牛头魔");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 2250u));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(50, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(50, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "鬼面甲胄(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "鬼面甲胄(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "火龙魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "火龙魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "玄天宝衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "玄天宝衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "修罗血衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(1750, "修罗血衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(60, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(60, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(60, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(60, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(150, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(220, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(500, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(500, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(350, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(750, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(750, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "虎威戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "雪玉戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "魔鬼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "幻魔石戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "破碎戒指"));
            table.Drops.Add(DropEntryDefinition.Item(180, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(180, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(750, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(300, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(450, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(750, "破碎手镯"));
            table.Drops.Add(DropEntryDefinition.Item(800, "幻魔石手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(150, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(450, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(450, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(450, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(500, "狂风项链"));
            table.Drops.Add(DropEntryDefinition.Item(750, "破碎项链"));
            table.Drops.Add(DropEntryDefinition.Item(800, "幻魔石项链"));
            table.Drops.Add(DropEntryDefinition.Item(3000, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(3000, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(3000, "绿魔石(大)"));

            registry.Drops.Register(table);
        }
    }
}
