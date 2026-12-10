using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/钳虫.txt
    /// Key：Drops/钳虫
    /// </summary>
    public sealed class Drops_钳虫_9638ac63 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/钳虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 450u));
            table.Drops.Add(DropEntryDefinition.Item(160, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(160, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(160, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(500, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(600, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(160, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(500, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(500, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(900, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(400, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(20000, "阎罗手套"));
            table.Drops.Add(DropEntryDefinition.Item(160, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(160, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "赤燐石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "木青石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "芷心石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "晴岚石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "青云石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "绿魔石(大)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(20, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(100, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(400, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(600, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "疾风药水"));
            table.Drops.Add(DropEntryDefinition.Item(15, "虫壳"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "寒冰掌"));
            table.Drops.Add(DropEntryDefinition.Item(1400, "气功波"));
            table.Drops.Add(DropEntryDefinition.Item(2, "龙之宝剑", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
