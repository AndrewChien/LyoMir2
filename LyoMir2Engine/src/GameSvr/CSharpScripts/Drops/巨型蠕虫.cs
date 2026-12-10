using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型蠕虫.txt
    /// Key：Drops/巨型蠕虫
    /// </summary>
    public sealed class Drops_巨型蠕虫_9f434db2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型蠕虫");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 350u));
            table.Drops.Add(DropEntryDefinition.Item(160, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(160, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(160, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(160, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(160, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(500, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(600, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(10000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(800, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(160, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(160, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(100, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(500, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(500, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(100, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(160, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(300, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(300, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(900, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(160, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(100, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(100, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(200, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(300, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(400, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(6000, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(1500, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(40, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(60, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(200, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(15, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(2, "老旧的项链", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
