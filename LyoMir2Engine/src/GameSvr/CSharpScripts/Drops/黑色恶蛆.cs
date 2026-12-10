using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑色恶蛆.txt
    /// Key：Drops/黑色恶蛆
    /// </summary>
    public sealed class Drops_黑色恶蛆_f9e212e7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑色恶蛆");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 250u));
            table.Drops.Add(DropEntryDefinition.Item(200, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(200, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(200, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(200, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(200, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(900, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(600, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(4000, "骷髅头盔"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "道士头盔"));
            table.Drops.Add(DropEntryDefinition.Item(200, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(600, "铂金项链"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(300, "斗士项链"));
            table.Drops.Add(DropEntryDefinition.Item(200, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(200, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(500, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(500, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(900, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(600, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(200, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(500, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(800, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(60, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(400, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(600, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(600, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(15, "虫壳"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑线"));

            registry.Drops.Register(table);
        }
    }
}
