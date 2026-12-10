using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型蠕虫0.txt
    /// Key：Drops/巨型蠕虫0
    /// </summary>
    public sealed class Drops_巨型蠕虫0_962692f6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型蠕虫0");

            table.Drops.Add(DropEntryDefinition.GoldDrop(1, 3500u));
            table.Drops.Add(DropEntryDefinition.Item(16, "破魂"));
            table.Drops.Add(DropEntryDefinition.Item(16, "斩马刀"));
            table.Drops.Add(DropEntryDefinition.Item(16, "偃月"));
            table.Drops.Add(DropEntryDefinition.Item(16, "降魔"));
            table.Drops.Add(DropEntryDefinition.Item(16, "墨铁刀"));
            table.Drops.Add(DropEntryDefinition.Item(50, "修罗"));
            table.Drops.Add(DropEntryDefinition.Item(60, "凝霜"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "炼狱"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "魔杖"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "银蛇"));
            table.Drops.Add(DropEntryDefinition.Item(1000, "双极刀"));
            table.Drops.Add(DropEntryDefinition.Item(80, "重盔甲(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "重盔甲(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法长袍(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "魔法长袍(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "灵魂战衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "灵魂战衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "残影魔衣(男)"));
            table.Drops.Add(DropEntryDefinition.Item(80, "残影魔衣(女)"));
            table.Drops.Add(DropEntryDefinition.Item(16, "灯笼项链"));
            table.Drops.Add(DropEntryDefinition.Item(16, "白色虎齿项链"));
            table.Drops.Add(DropEntryDefinition.Item(10, "白金项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "蓝翡翠项链"));
            table.Drops.Add(DropEntryDefinition.Item(50, "竹笛"));
            table.Drops.Add(DropEntryDefinition.Item(50, "放大镜"));
            table.Drops.Add(DropEntryDefinition.Item(10, "尽力手镯"));
            table.Drops.Add(DropEntryDefinition.Item(10, "魔法手镯"));
            table.Drops.Add(DropEntryDefinition.Item(16, "坚固手套"));
            table.Drops.Add(DropEntryDefinition.Item(30, "黑檀手镯"));
            table.Drops.Add(DropEntryDefinition.Item(30, "道士手镯"));
            table.Drops.Add(DropEntryDefinition.Item(90, "死神手套"));
            table.Drops.Add(DropEntryDefinition.Item(16, "金手镯"));
            table.Drops.Add(DropEntryDefinition.Item(100, "幽灵手套"));
            table.Drops.Add(DropEntryDefinition.Item(10, "黑色水晶戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "蛇眼戒指"));
            table.Drops.Add(DropEntryDefinition.Item(10, "珍珠戒指"));
            table.Drops.Add(DropEntryDefinition.Item(20, "金戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "骷髅戒指"));
            table.Drops.Add(DropEntryDefinition.Item(30, "生铁戒指"));
            table.Drops.Add(DropEntryDefinition.Item(40, "魅力戒指"));
            table.Drops.Add(DropEntryDefinition.Item(40, "道德戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "降妖除魔戒指"));
            table.Drops.Add(DropEntryDefinition.Item(600, "珊瑚戒指"));
            table.Drops.Add(DropEntryDefinition.Item(2000, "狂风戒指"));
            table.Drops.Add(DropEntryDefinition.Item(150, "赤燐石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "木青石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "芷心石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "晴岚石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "青云石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(150, "绿魔石(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "体力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "魔力恢复药(中)"));
            table.Drops.Add(DropEntryDefinition.Item(8, "体力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(8, "魔力恢复药(大)"));
            table.Drops.Add(DropEntryDefinition.Item(4, "太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(6, "强效太阳水"));
            table.Drops.Add(DropEntryDefinition.Item(20, "万年雪霜"));
            table.Drops.Add(DropEntryDefinition.Item(5, "颚骨"));
            table.Drops.Add(DropEntryDefinition.Item(2, "老旧的项链", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
